namespace Operarius.Tests
{
    public class ManualPeriodicLogicDriverTester : PeriodicLogicDriverTester
    {
        [Test]
        public Task CanRestartAfterStop()
        {
            return RestartAfterStopScenario();
        }

        [Test]
        public Task StopNowDetachesLogicAndAllowsRestart()
        {
            return RunWithWrapper(wrapper => ManualDriverScenarios.StopNowDetachesLogicAndAllowsRestart(
                (ManualLogicDriverWrapper<IPeriodicLogicDriverCtl>)wrapper,
                () => new PeriodicTestLogic { TicksCount = 1000 },
                () => new PeriodicTestLogic { TicksCount = 2 },
                WaitForStopTimeout));
        }

        [Test]
        public void StopNow_OnIdleDriver_DoesNotAffectNextLogic()
        {
            ManualDriverScenarios.StopNowOnIdleDriverDoesNotAffectNextStart(
                new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10)),
                new PeriodicTestLogic { TicksCount = 2 },
                DateTime.MinValue.AddDays(1));
        }

        [Test]
        public void NegativePeriod_ThrowsOnConstruction()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(-1)));
        }

        [Test]
        public void ZeroPeriod_TicksOnEveryCall()
        {
            var driver = new ManualPeriodicLogicDriver(TimeSpan.Zero);
            var logic = new PeriodicTestLogic { TicksCount = 3 };
            var errors = new List<Exception>();
            driver.ErrorStream += errors.Add;

            Assert.That(driver.Start(logic), Is.EqualTo(LogicStartResult.Success));
            DateTime now = DateTime.MinValue;
            Assert.That(driver.Tick(now), Is.True);
            Assert.That(logic.TickInvoked, Is.EqualTo(1));
            Assert.That(driver.Tick(now), Is.True);
            Assert.That(logic.TickInvoked, Is.EqualTo(2));
            Assert.That(driver.Tick(now), Is.False);
            Assert.That(logic.TickInvoked, Is.EqualTo(3));
            Assert.That(logic.StopInvoked, Is.True);
            Assert.That(driver.IsRunning, Is.False);
            Assert.That(errors, Is.Empty);
        }

        protected override ILogicDriverWrapper<IPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : ManualLogicDriverWrapper<IPeriodicLogicDriverCtl>
        {
            public DriverWrapper()
                : base(new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10)))
            {
            }
        }
    }
}
