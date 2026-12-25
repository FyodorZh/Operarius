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
                () => new PeriodicTestLogic { TicksCount = 2 },
                WaitForStopTimeout));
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
