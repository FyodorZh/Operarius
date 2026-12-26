using System.Diagnostics;

namespace Operarius.Tests
{
    public abstract class LogicDriverTester<TStartTickStop, TDriverCtl>
        where TDriverCtl : class, ILogicDriverCtl
        where TStartTickStop : PeriodicLikeTestLogic<TDriverCtl>, new()
    {
        protected static readonly TimeSpan WaitForStopTimeout = TimeSpan.FromSeconds(10);

        protected abstract ILogicDriverWrapper<TDriverCtl> CreateWrapper();
        
        [Test]
        public Task RunOk()
        {
            return DoTest(() => new TStartTickStop());
        }
        
        [Test]
        public Task RunErrorOnStart()
        {
            return DoTest(() => new TStartTickStop() { ErrorOnStart = true });
        }
        
        [Test]
        public Task RunExceptionOnStart()
        {
            return DoTest(() => new TStartTickStop() { CrashOnStart = true });
        }
        
        [Test]
        public Task RunExceptionOnTick()
        {
            return DoTest(() => new TStartTickStop() { CrashOnTick = true });
        }
        
        [Test]
        public Task RunExceptionOnStop()
        {
            return DoTest(() => new TStartTickStop() { CrashOnStop = true});
        }
        
        [Test]
        public Task RunExceptionOnStartAndStop()
        {
            return DoTest(() => new TStartTickStop() { CrashOnStart = true, CrashOnStop = true});
        }
        
        [Test]
        public Task RunExceptionOnTickAndStop()
        {
            return DoTest(() => new TStartTickStop() { CrashOnTick = true, CrashOnStop = true});
        }

        private Task DoTest(Func<TStartTickStop> logicFactory)
        {
            return RunWithWrapper(wrapper => DoTest(logicFactory(), wrapper));
        }

        protected async Task RunWithWrapper(Func<ILogicDriverWrapper<TDriverCtl>, Task> body)
        {
            var wrapper = CreateWrapper();
            await wrapper.WaitForStart().WaitAsync(WaitForStopTimeout);
            try
            {
                await body(wrapper);
            }
            finally
            {
                await wrapper.WaitForFinish().WaitAsync(WaitForStopTimeout);
            }
        }

        private async Task DoTest(
            PeriodicLikeTestLogic<TDriverCtl> logic,
            ILogicDriverWrapper<TDriverCtl> wrapper)
        {
            var driver = wrapper.Driver;
            var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
            Task logicStopped = observer.WaitForLogicStopped(logic);

            var startResult = driver.Start(logic);

            if (logic.ErrorOnStart || logic.CrashOnStart)
            {
                if (logic.ErrorOnStart)
                {
                    Assert.That(startResult, Is.EqualTo(LogicStartResult.FailedToStart));
                    Assert.That(observer.Errors, Is.Empty);
                    Assert.That(logic.StartInvoked, Is.EqualTo(true));
                    Assert.That(logic.TickInvoked, Is.EqualTo(0));
                    Assert.That(logic.StopInvoked, Is.EqualTo(true));
                }
                else if (logic.CrashOnStart)
                {
                    Assert.That(startResult, Is.EqualTo(LogicStartResult.FailedToStart));
                    Assert.That(observer.Errors, Has.Count.EqualTo(logic.CrashOnStop ? 2 : 1));
                    Assert.That(logic.StartInvoked, Is.EqualTo(true));
                    Assert.That(logic.TickInvoked, Is.EqualTo(0));
                    Assert.That(logic.StopInvoked, Is.EqualTo(true));
                }

                await FinishDriver(wrapper, logic);
                Assert.That(observer.GetStopCount(logic), Is.EqualTo(1));
                Assert.That(observer.TotalStopCount, Is.EqualTo(1));
                return;
            }

            Assert.That(startResult, Is.EqualTo(LogicStartResult.Success));
            
            await logicStopped.WaitAsync(WaitForStopTimeout);
            await FinishDriver(wrapper, logic);
            
            Assert.That(logic.StopInvoked, Is.EqualTo(true));
            Assert.That(observer.GetStopCount(logic), Is.EqualTo(1));
            Assert.That(observer.TotalStopCount, Is.EqualTo(1));
            
            if (logic.CrashOnTick && logic.CrashOnStop)
            {
                Assert.That(observer.Errors, Has.Count.EqualTo(2));
                Assert.That(logic.TickInvoked, Is.EqualTo(1));
            }
            else if (logic.CrashOnTick)
            {
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
                Assert.That(logic.TickInvoked, Is.EqualTo(1));
            }
            else if (logic.CrashOnStop)
            {
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
                Assert.That(logic.TickInvoked, Is.EqualTo(logic.TicksCount));
            }
            else
            {
                Assert.That(observer.Errors, Is.Empty);
                Assert.That(logic.TickInvoked, Is.EqualTo(logic.TicksCount));
            }
        }

        private static async Task FinishDriver(
            ILogicDriverWrapper<TDriverCtl> wrapper,
            PeriodicLikeTestLogic<TDriverCtl> logic)
        {
            int tickInvoked = logic.TickInvoked;
            await wrapper.WaitForFinish().WaitAsync(WaitForStopTimeout);
            Assert.That(logic.TickInvoked, Is.EqualTo(tickInvoked));
        }

        protected async Task RunTwoLogicsConcurrentlyScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var firstLogic = new TStartTickStop { TicksCount = 3 };
                var secondLogic = new TStartTickStop { TicksCount = 6 };
                Task firstStopped = observer.WaitForLogicStopped(firstLogic);
                Task secondStopped = observer.WaitForLogicStopped(secondLogic);

                Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.Success));

                await Task.WhenAll(firstStopped, secondStopped).WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(firstLogic);
                AssertLogicCompleted(secondLogic);
                Assert.That(observer.GetStopCount(firstLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(secondLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
            });
        }

        protected async Task OneLogicStopsWhileAnotherContinuesScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var shortLogic = new TStartTickStop { TicksCount = 2 };
                var longLogic = new TStartTickStop { TicksCount = 1000 };
                Task shortStopped = observer.WaitForLogicStopped(shortLogic);
                Task longStopped = observer.WaitForLogicStopped(longLogic);

                Assert.That(driver.Start(shortLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(longLogic), Is.EqualTo(LogicStartResult.Success));

                await shortStopped.WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(shortLogic);
                Assert.That(longLogic.StartInvoked, Is.True);
                Assert.That(longLogic.StopInvoked, Is.False);
                Assert.That(observer.GetStopCount(shortLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(longLogic), Is.EqualTo(0));

                longLogic.StopRequested = true;

                await longStopped.WaitAsync(WaitForStopTimeout);

                Assert.That(longLogic.StopInvoked, Is.True);
                Assert.That(longLogic.TickInvoked, Is.LessThan(longLogic.TicksCount));
                Assert.That(observer.GetStopCount(longLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
            });
        }

        protected async Task StartNewLogicAfterAllLogicsStopScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var firstLogic = new TStartTickStop { TicksCount = 2 };
                var secondLogic = new TStartTickStop { TicksCount = 3 };
                Task firstStopped = observer.WaitForLogicStopped(firstLogic);
                Task secondStopped = observer.WaitForLogicStopped(secondLogic);

                Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.Success));

                await Task.WhenAll(firstStopped, secondStopped).WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(firstLogic);
                AssertLogicCompleted(secondLogic);

                var thirdLogic = new TStartTickStop { TicksCount = 3 };
                Task thirdStopped = observer.WaitForLogicStopped(thirdLogic);

                Assert.That(driver.Start(thirdLogic), Is.EqualTo(LogicStartResult.Success));
                await thirdStopped.WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(thirdLogic);
                Assert.That(observer.GetStopCount(firstLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(secondLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(thirdLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
            });
        }

        protected async Task TickCrashIsIsolatedScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var normalLogic = new TStartTickStop { TicksCount = 5 };
                var crashingLogic = new TStartTickStop { TicksCount = 5, CrashOnTick = true };
                Task normalStopped = observer.WaitForLogicStopped(normalLogic);
                Task crashingStopped = observer.WaitForLogicStopped(crashingLogic);

                Assert.That(driver.Start(normalLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(crashingLogic), Is.EqualTo(LogicStartResult.Success));

                await Task.WhenAll(normalStopped, crashingStopped).WaitAsync(WaitForStopTimeout);

                Assert.That(crashingLogic.StartInvoked, Is.True);
                Assert.That(crashingLogic.TickInvoked, Is.EqualTo(1));
                Assert.That(crashingLogic.StopInvoked, Is.True);
                AssertLogicCompleted(normalLogic);
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
                Assert.That(observer.GetStopCount(normalLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(crashingLogic), Is.EqualTo(1));

                var thirdLogic = new TStartTickStop { TicksCount = 2 };
                Task thirdStopped = observer.WaitForLogicStopped(thirdLogic);

                Assert.That(driver.Start(thirdLogic), Is.EqualTo(LogicStartResult.Success));
                await thirdStopped.WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(thirdLogic);
                Assert.That(observer.GetStopCount(thirdLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
            });
        }

        protected async Task StopCrashIsIsolatedScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var normalLogic = new TStartTickStop { TicksCount = 5 };
                var crashingLogic = new TStartTickStop { TicksCount = 2, CrashOnStop = true };
                Task normalStopped = observer.WaitForLogicStopped(normalLogic);
                Task crashingStopped = observer.WaitForLogicStopped(crashingLogic);

                Assert.That(driver.Start(normalLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(crashingLogic), Is.EqualTo(LogicStartResult.Success));

                await Task.WhenAll(normalStopped, crashingStopped).WaitAsync(WaitForStopTimeout);

                Assert.That(crashingLogic.StartInvoked, Is.True);
                Assert.That(crashingLogic.TickInvoked, Is.EqualTo(2));
                Assert.That(crashingLogic.StopInvoked, Is.True);
                AssertLogicCompleted(normalLogic);
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
                Assert.That(observer.GetStopCount(normalLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(crashingLogic), Is.EqualTo(1));

                var thirdLogic = new TStartTickStop { TicksCount = 2 };
                Task thirdStopped = observer.WaitForLogicStopped(thirdLogic);

                Assert.That(driver.Start(thirdLogic), Is.EqualTo(LogicStartResult.Success));
                await thirdStopped.WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(thirdLogic);
                Assert.That(observer.GetStopCount(thirdLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
            });
        }

        protected async Task FailedStartIsIsolatedScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var normalLogic = new TStartTickStop { TicksCount = 5 };
                var errorStartLogic = new TStartTickStop { ErrorOnStart = true };
                var crashStartLogic = new TStartTickStop { CrashOnStart = true };
                Task normalStopped = observer.WaitForLogicStopped(normalLogic);
                Task errorStartStopped = observer.WaitForLogicStopped(errorStartLogic);
                Task crashStartStopped = observer.WaitForLogicStopped(crashStartLogic);

                Assert.That(driver.Start(normalLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(errorStartLogic), Is.EqualTo(LogicStartResult.FailedToStart));
                Assert.That(driver.Start(crashStartLogic), Is.EqualTo(LogicStartResult.FailedToStart));
                Assert.That(errorStartStopped.IsCompleted, Is.True);
                Assert.That(crashStartStopped.IsCompleted, Is.True);

                await normalStopped.WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(normalLogic);
                Assert.That(errorStartLogic.StartInvoked, Is.True);
                Assert.That(errorStartLogic.StopInvoked, Is.True);
                Assert.That(errorStartLogic.TickInvoked, Is.EqualTo(0));
                Assert.That(crashStartLogic.StartInvoked, Is.True);
                Assert.That(crashStartLogic.StopInvoked, Is.True);
                Assert.That(crashStartLogic.TickInvoked, Is.EqualTo(0));
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
                Assert.That(observer.GetStopCount(normalLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(errorStartLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(crashStartLogic), Is.EqualTo(1));

                var thirdLogic = new TStartTickStop { TicksCount = 2 };
                Task thirdStopped = observer.WaitForLogicStopped(thirdLogic);

                Assert.That(driver.Start(thirdLogic), Is.EqualTo(LogicStartResult.Success));
                await thirdStopped.WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(thirdLogic);
                Assert.That(observer.GetStopCount(thirdLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
            });
        }

        protected async Task FinishStopsAllActiveLogicsScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var firstLogic = new TStartTickStop { TicksCount = 1000 };
                var secondLogic = new TStartTickStop { TicksCount = 1000 };
                Task firstStopped = observer.WaitForLogicStopped(firstLogic);
                Task secondStopped = observer.WaitForLogicStopped(secondLogic);

                Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.Success));

                await WaitUntilAsync(
                    () => firstLogic.TickInvoked > 0 && secondLogic.TickInvoked > 0,
                    WaitForStopTimeout);

                await wrapper.WaitForFinish().WaitAsync(WaitForStopTimeout);
                await Task.WhenAll(firstStopped, secondStopped).WaitAsync(WaitForStopTimeout);

                Assert.That(firstLogic.StartInvoked, Is.True);
                Assert.That(firstLogic.StopInvoked, Is.True);
                Assert.That(firstLogic.TickInvoked, Is.LessThan(firstLogic.TicksCount));
                Assert.That(secondLogic.StartInvoked, Is.True);
                Assert.That(secondLogic.StopInvoked, Is.True);
                Assert.That(secondLogic.TickInvoked, Is.LessThan(secondLogic.TicksCount));
                Assert.That(observer.GetStopCount(firstLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(secondLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);

                Assert.That(
                    driver.Start(new TStartTickStop { TicksCount = 1 }),
                    Is.EqualTo(LogicStartResult.DriverIsNotActive));
            });
        }

        protected static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (!condition())
            {
                if (stopwatch.Elapsed > timeout)
                {
                    Assert.Fail("Condition was not met within the timeout.");
                }
                await Task.Delay(1);
            }
        }

        protected async Task RestartAfterStopScenario()
        {
            await RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<TDriverCtl>(driver);
                var firstLogic = new TStartTickStop { TicksCount = 2 };
                Task firstStopped = observer.WaitForLogicStopped(firstLogic);

                Assert.That(driver.Start(firstLogic), Is.EqualTo(LogicStartResult.Success));
                await firstStopped.WaitAsync(WaitForStopTimeout);
                AssertLogicCompleted(firstLogic);
                Assert.That(observer.GetStopCount(firstLogic), Is.EqualTo(1));

                var secondLogic = new TStartTickStop { TicksCount = 2 };
                Task secondStopped = observer.WaitForLogicStopped(secondLogic);

                Assert.That(driver.Start(secondLogic), Is.EqualTo(LogicStartResult.Success));
                await secondStopped.WaitAsync(WaitForStopTimeout);
                AssertLogicCompleted(secondLogic);
                Assert.That(observer.GetStopCount(secondLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
            });
        }

        private static void AssertLogicCompleted(PeriodicLikeTestLogic<TDriverCtl> logic)
        {
            Assert.That(logic.StartInvoked, Is.True);
            Assert.That(logic.StopInvoked, Is.True);
            Assert.That(logic.TickInvoked, Is.EqualTo(logic.TicksCount));
        }
    }
}
