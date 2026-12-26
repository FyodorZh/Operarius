namespace Operarius.Tests
{
    public class ManualSemiPeriodicLogicDriverTester : SemiPeriodicLogicDriverTester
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
                (ManualLogicDriverWrapper<ISemiPeriodicLogicDriverCtl>)wrapper,
                () => new SemiPeriodicTestLogic { TicksCount = 1000 },
                () => new SemiPeriodicTestLogic { TicksCount = 2 },
                WaitForStopTimeout));
        }

        [Test]
        public void StopNow_OnIdleDriver_DoesNotAffectNextLogic()
        {
            ManualDriverScenarios.StopNowOnIdleDriverDoesNotAffectNextStart(
                new ManualSemiPeriodicLogicDriver(),
                new SemiPeriodicTestLogic { TicksCount = 2 },
                DateTime.MinValue.AddDays(1));
        }

        protected override ILogicDriverWrapper<ISemiPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : ManualLogicDriverWrapper<ISemiPeriodicLogicDriverCtl>
        {
            public DriverWrapper()
                : base(new ManualSemiPeriodicLogicDriver())
            {
            }
        }
    }
}
