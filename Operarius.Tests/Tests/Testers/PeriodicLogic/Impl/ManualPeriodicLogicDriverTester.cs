namespace Operarius.Tests
{
    public class ManualPeriodicLogicDriverTester : PeriodicLogicDriverTester
    {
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
