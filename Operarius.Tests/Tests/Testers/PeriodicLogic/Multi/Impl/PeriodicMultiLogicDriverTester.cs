namespace Operarius.Tests
{
    public class PeriodicMultiLogicDriverTester : PeriodicLogicMultiDriverTester
    {
        protected override ILogicDriverWrapper<IPeriodicLogicDriverCtl> CreateWrapper()
        {
            return new DriverWrapper();
        }

        private sealed class DriverWrapper : OuterDrivenMultiLogicDriverWrapper<IPeriodicLogicDriverCtl, PeriodicMultiLogicDriver>
        {
            public DriverWrapper()
                : base(
                    () => new PeriodicMultiLogicDriver(TimeSpan.FromMilliseconds(10)),
                    NowDateTimeProvider.Instance)
            {
            }
        }
    }
}
