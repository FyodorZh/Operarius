namespace Operarius.Tests
{
    public abstract class NonPeriodicLogicMultiDriverTester : NonPeriodicLogicDriverTester
    {
        [Test]
        public Task RunTwoLogicsConcurrently()
        {
            return RunTwoLogicsConcurrentlyScenario();
        }

        [Test]
        public Task OneLogicStopsWhileAnotherContinues()
        {
            return OneLogicStopsWhileAnotherContinuesScenario();
        }

        [Test]
        public Task CanStartNewLogicAfterAllLogicsStop()
        {
            return StartNewLogicAfterAllLogicsStopScenario();
        }

        [Test]
        public Task TickCrashIsIsolated()
        {
            return TickCrashIsIsolatedScenario();
        }

        [Test]
        public Task StopCrashIsIsolated()
        {
            return StopCrashIsIsolatedScenario();
        }

        [Test]
        public Task FailedStartIsIsolated()
        {
            return FailedStartIsIsolatedScenario();
        }

        [Test]
        public Task FinishStopsAllActiveLogicsAndDeactivatesDriver()
        {
            return FinishStopsAllActiveLogicsScenario();
        }

        [Test]
        public Task IdleLogicIsNotTickedAndFinishStopsIt()
        {
            return RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<INonPeriodicLogicDriverCtl>(driver);
                var activeLogic = new NonPeriodicTestLogic { TicksCount = 3 };
                var idleLogic = new InertNonPeriodicTestLogic();
                Task activeStopped = observer.WaitForLogicStopped(activeLogic);
                Task idleStopped = observer.WaitForLogicStopped(idleLogic);

                Assert.That(driver.Start(activeLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(idleLogic), Is.EqualTo(LogicStartResult.Success));

                await activeStopped.WaitAsync(WaitForStopTimeout);

                Assert.That(activeLogic.StartInvoked, Is.True);
                Assert.That(activeLogic.StopInvoked, Is.True);
                Assert.That(activeLogic.TickInvoked, Is.EqualTo(activeLogic.TicksCount));
                Assert.That(idleLogic.StartInvoked, Is.True);
                Assert.That(idleLogic.TickInvoked, Is.EqualTo(0));
                Assert.That(idleLogic.StopInvoked, Is.False);
                Assert.That(observer.GetStopCount(idleLogic), Is.EqualTo(0));

                await wrapper.WaitForFinish().WaitAsync(WaitForStopTimeout);
                await idleStopped.WaitAsync(WaitForStopTimeout);

                Assert.That(idleLogic.StopInvoked, Is.True);
                Assert.That(idleLogic.TickInvoked, Is.EqualTo(0));
                Assert.That(observer.GetStopCount(activeLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(idleLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
                Assert.That(
                    driver.Start(new NonPeriodicTestLogic()),
                    Is.EqualTo(LogicStartResult.DriverIsNotActive));
            });
        }

        [Test]
        public Task ConcurrentStartsAreAccepted()
        {
            return RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<INonPeriodicLogicDriverCtl>(driver);
                NonPeriodicTestLogic[] logics = Enumerable.Range(0, 5)
                    .Select(_ => new NonPeriodicTestLogic { TicksCount = 2 })
                    .ToArray();
                Task[] stopped = logics.Select(logic => observer.WaitForLogicStopped(logic)).ToArray();

                LogicStartResult[] results = await Task.WhenAll(
                    logics.Select(logic => Task.Run(() => driver.Start(logic))));

                Assert.That(results, Is.All.EqualTo(LogicStartResult.Success));
                await Task.WhenAll(stopped).WaitAsync(WaitForStopTimeout);

                foreach (var logic in logics)
                {
                    Assert.That(logic.StartInvoked, Is.True);
                    Assert.That(logic.StopInvoked, Is.True);
                    Assert.That(logic.TickInvoked, Is.EqualTo(logic.TicksCount));
                    Assert.That(observer.GetStopCount(logic), Is.EqualTo(1));
                }
                Assert.That(observer.Errors, Is.Empty);

                await wrapper.WaitForFinish().WaitAsync(WaitForStopTimeout);

                Assert.That(
                    driver.Start(new NonPeriodicTestLogic()),
                    Is.EqualTo(LogicStartResult.DriverIsNotActive));
            });
        }

        private sealed class InertNonPeriodicTestLogic : INonPeriodicLogic
        {
            public bool StartInvoked;
            public bool StopInvoked;
            public int TickInvoked;

            public bool LogicStarted(INonPeriodicLogicDriverCtl driver)
            {
                StartInvoked = true;
                return true;
            }

            public void LogicStopped()
            {
                StopInvoked = true;
            }

            public void LogicTick(INonPeriodicLogicDriverCtl driver)
            {
                TickInvoked++;
            }
        }
    }
}
