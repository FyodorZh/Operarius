namespace Operarius.Tests
{
    public class PeriodicLogicCheckerTester
    {
        [Test]
        public void ValidLifecycle_DoesNotReportFailures()
        {
            var innerLogic = new PeriodicTestLogic();
            var failures = new List<string>();
            var checker = innerLogic.Test(failures.Add);
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));

            Assert.That(checker.LogicStarted(driver), Is.True);
            for (int i = 0; i < innerLogic.TicksCount; i++)
            {
                checker.LogicTick(driver);
            }
            checker.LogicStopped();

            Assert.That(failures, Is.Empty);
            Assert.That(innerLogic.StartInvoked, Is.True);
            Assert.That(innerLogic.StopInvoked, Is.True);
            Assert.That(innerLogic.TickInvoked, Is.EqualTo(innerLogic.TicksCount));
        }

#if DEBUG
        [Test]
        public void TickBeforeStart_ReportsFailure()
        {
            var failures = new List<string>();
            var checker = new PeriodicTestLogic().Test(failures.Add);
            var driver = new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));

            try
            {
                checker.LogicTick(driver);
            }
            catch
            {
                // The invariant checker may throw instead of only reporting.
            }

            Assert.That(failures, Is.Not.Empty);
        }
#endif
    }
}
