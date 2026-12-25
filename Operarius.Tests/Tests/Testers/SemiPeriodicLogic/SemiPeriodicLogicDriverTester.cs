namespace Operarius.Tests
{
    public abstract class SemiPeriodicLogicDriverTester : LogicDriverTester<SemiPeriodicTestLogic, ISemiPeriodicLogicDriverCtl>
    {
        [Test]
        public Task NegativeDelayStopsLogicAndReportsError()
        {
            return RunWithWrapper(async wrapper =>
            {
                var driver = wrapper.Driver;
                var observer = new LogicDriverTestObserver<ISemiPeriodicLogicDriverCtl>(driver);
                var logic = new SemiPeriodicTestLogic
                {
                    TickDelay = TimeSpan.FromMilliseconds(-1)
                };
                Task stopped = observer.WaitForLogicStopped(logic);

                Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
                await stopped.WaitAsync(WaitForStopTimeout);

                Assert.That(logic.StartInvoked, Is.True);
                Assert.That(logic.StopInvoked, Is.True);
                Assert.That(logic.TickInvoked, Is.EqualTo(1));
                Assert.That(observer.Errors, Has.Count.EqualTo(1));
                Assert.That(observer.Errors[0], Is.InstanceOf<InvalidOperationException>());
                Assert.That(observer.GetStopCount(logic), Is.EqualTo(1));
                Assert.That(observer.TotalStopCount, Is.EqualTo(1));
            });
        }
    }
}
