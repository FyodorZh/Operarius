namespace Operarius.Tests
{
    public class SemiPeriodicMultiLogicDriverTester : SemiPeriodicLogicMultiDriverTester
    {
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
