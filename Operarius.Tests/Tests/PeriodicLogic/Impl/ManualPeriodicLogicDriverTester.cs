namespace Operarius.Tests
{
    public class ManualPeriodicLogicDriverTester : PeriodicLogicDriverTester
    {
        protected override ILogicDriver<IPeriodicLogicDriverCtl> GetDriver()
        {
            return new ManualPeriodicLogicDriver(TimeSpan.FromMilliseconds(10));
        }
    }
}
