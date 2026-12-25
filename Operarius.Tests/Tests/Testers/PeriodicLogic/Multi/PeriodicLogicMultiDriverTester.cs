namespace Operarius.Tests
{
    public abstract class PeriodicLogicMultiDriverTester : PeriodicLogicDriverTester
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
        public void RejectsNonPositivePeriod()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PeriodicMultiLogicDriver(TimeSpan.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PeriodicMultiLogicDriver(TimeSpan.FromMilliseconds(-1)));
        }
    }
}
