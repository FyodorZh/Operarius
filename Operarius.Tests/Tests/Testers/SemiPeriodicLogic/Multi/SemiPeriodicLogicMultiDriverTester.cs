namespace Operarius.Tests
{
    public abstract class SemiPeriodicLogicMultiDriverTester : SemiPeriodicLogicDriverTester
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
        public Task LogicsWithDifferentDelaysRunIndependently()
        {
            return RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<ISemiPeriodicLogicDriverCtl>(driver);
                var fastLogic = new SemiPeriodicTestLogic
                {
                    TicksCount = 2,
                    TickDelay = TimeSpan.FromMilliseconds(1)
                };
                var slowLogic = new SemiPeriodicTestLogic
                {
                    TicksCount = 1000,
                    TickDelay = TimeSpan.FromMilliseconds(25)
                };
                Task fastStopped = observer.WaitForLogicStopped(fastLogic);
                Task slowStopped = observer.WaitForLogicStopped(slowLogic);

                Assert.That(driver.Start(fastLogic), Is.EqualTo(LogicStartResult.Success));
                Assert.That(driver.Start(slowLogic), Is.EqualTo(LogicStartResult.Success));

                await fastStopped.WaitAsync(WaitForStopTimeout);

                AssertLogicCompleted(fastLogic);
                Assert.That(slowLogic.StartInvoked, Is.True);
                Assert.That(slowLogic.StopInvoked, Is.False);
                Assert.That(observer.GetStopCount(fastLogic), Is.EqualTo(1));
                Assert.That(observer.GetStopCount(slowLogic), Is.EqualTo(0));

                slowLogic.StopRequested = true;
                await slowStopped.WaitAsync(WaitForStopTimeout);

                Assert.That(slowLogic.StopInvoked, Is.True);
                Assert.That(slowLogic.TickInvoked, Is.LessThan(slowLogic.TicksCount));
                Assert.That(observer.GetStopCount(slowLogic), Is.EqualTo(1));
                Assert.That(observer.Errors, Is.Empty);
            });
        }

        private static void AssertLogicCompleted(SemiPeriodicTestLogic logic)
        {
            Assert.That(logic.StartInvoked, Is.True);
            Assert.That(logic.StopInvoked, Is.True);
            Assert.That(logic.TickInvoked, Is.EqualTo(logic.TicksCount));
        }
    }
}
