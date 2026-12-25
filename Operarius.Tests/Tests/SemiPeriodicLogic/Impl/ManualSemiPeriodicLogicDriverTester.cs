namespace Operarius.Tests
{
    public class ManualSemiPeriodicLogicDriverTester : SemiPeriodicLogicDriverTester
    {
        protected override ILogicDriver<ISemiPeriodicLogicDriverCtl> GetDriver()
        {
            return new ManualSemiPeriodicLogicDriver();
        }
    }
}
