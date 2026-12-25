namespace Operarius.Tests
{
    public interface ILogicDriverWrapper<TLogicDriverCtl>
        where TLogicDriverCtl : class, ILogicDriverCtl
    {
        ILogicDriver<TLogicDriverCtl> Driver { get; }

        Task WaitForStart();

        Task WaitForFinish();
    }
}
