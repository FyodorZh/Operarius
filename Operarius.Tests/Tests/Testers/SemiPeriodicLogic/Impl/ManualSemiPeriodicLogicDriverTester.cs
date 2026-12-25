namespace Operarius.Tests
{
    public class ManualSemiPeriodicLogicDriverTester : SemiPeriodicLogicDriverTester
    {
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
