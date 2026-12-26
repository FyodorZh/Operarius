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
    }
}
