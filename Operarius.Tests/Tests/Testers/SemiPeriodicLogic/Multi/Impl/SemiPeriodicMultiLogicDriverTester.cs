namespace Operarius.Tests
{
    public class SemiPeriodicMultiLogicDriverTester : SemiPeriodicLogicMultiDriverTester
    {
        [Test]
        public void LogicsWithDifferentDelaysRunIndependently()
        {
            var multiDriver = new SemiPeriodicMultiLogicDriver();
            var outerDriver = new ManualSemiPeriodicLogicDriver();
            var observer = new LogicDriverTestObserver<ISemiPeriodicLogicDriverCtl>(multiDriver);
            var fastLogic = new SemiPeriodicTestLogic
            {
                TicksCount = 2,
                TickDelay = TimeSpan.FromMilliseconds(10)
            };
            var slowLogic = new SemiPeriodicTestLogic
            {
                TicksCount = 2,
                TickDelay = TimeSpan.FromMilliseconds(100)
            };

            Assert.That(outerDriver.Start(multiDriver), Is.EqualTo(LogicStartResult.Success));
            Assert.That(multiDriver.Start(fastLogic), Is.EqualTo(LogicStartResult.Success));
            Assert.That(multiDriver.Start(slowLogic), Is.EqualTo(LogicStartResult.Success));

            DateTime now = DateTime.MinValue.AddDays(1);
            Assert.That(outerDriver.Tick(now), Is.True);

            Assert.That(fastLogic.TickInvoked, Is.EqualTo(1));
            Assert.That(slowLogic.TickInvoked, Is.EqualTo(1));
            Assert.That(fastLogic.StopInvoked, Is.False);
            Assert.That(slowLogic.StopInvoked, Is.False);

            now = now.AddMilliseconds(10);
            Assert.That(outerDriver.Tick(now), Is.True);

            Assert.That(fastLogic.TickInvoked, Is.EqualTo(2));
            Assert.That(fastLogic.StopInvoked, Is.True);
            Assert.That(slowLogic.TickInvoked, Is.EqualTo(1));
            Assert.That(slowLogic.StopInvoked, Is.False);
            Assert.That(observer.GetStopCount(fastLogic), Is.EqualTo(1));
            Assert.That(observer.GetStopCount(slowLogic), Is.EqualTo(0));

            now = now.AddMilliseconds(90);
            Assert.That(outerDriver.Tick(now), Is.True);

            Assert.That(slowLogic.TickInvoked, Is.EqualTo(2));
            Assert.That(slowLogic.StopInvoked, Is.True);
            Assert.That(observer.GetStopCount(fastLogic), Is.EqualTo(1));
            Assert.That(observer.GetStopCount(slowLogic), Is.EqualTo(1));
            Assert.That(observer.Errors, Is.Empty);

            outerDriver.StopNow();
            Assert.That(outerDriver.Tick(now.AddSeconds(1)), Is.False);
            Assert.That(outerDriver.IsRunning, Is.False);
        }

        protected override ILogicDriverWrapper<ISemiPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : OuterDrivenMultiLogicDriverWrapper<ISemiPeriodicLogicDriverCtl, SemiPeriodicMultiLogicDriver>
        {
            public DriverWrapper()
                : base(
                    () => new SemiPeriodicMultiLogicDriver(),
                    UtcNowDateTimeProvider.Instance)
            {
            }
        }
    }
}
