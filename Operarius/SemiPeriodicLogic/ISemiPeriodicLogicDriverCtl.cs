namespace Operarius
{
    public interface ISemiPeriodicLogicDriverCtl : ILogicDriverCtl
    {
    }

    internal interface ITickRescheduleSource
    {
        void RequestImmediateTick();
    }
}