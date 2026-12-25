namespace Operarius.Tests
{
    public abstract class PeriodicLogicDriverTester : LogicDriverTester<PeriodicTestLogic, IPeriodicLogicDriverCtl>
    {
        [Test]
        public Task LogicReceivesPositivePeriod()
        {
            return RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<IPeriodicLogicDriverCtl>(driver);
                var logic = new PeriodicTestLogic { TicksCount = 1 };
                Task stopped = observer.WaitForLogicStopped(logic);

                Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
                await stopped.WaitAsync(WaitForStopTimeout);

                Assert.That(logic.ObservedPeriod.HasValue, Is.True);
                Assert.That(logic.ObservedPeriod.GetValueOrDefault(), Is.GreaterThan(TimeSpan.Zero));
                Assert.That(observer.Errors, Is.Empty);
            });
        }
    }
}
