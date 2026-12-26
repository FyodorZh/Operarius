namespace Operarius.Tests
{
    public class PeriodicLikeTestLogic<TLogicDriverCtl> : ILogic<TLogicDriverCtl>
        where TLogicDriverCtl : ILogicDriverCtl
    {
        public int TicksCount { get; init; } = 10;
        public bool ErrorOnStart = false;
        public bool CrashOnStart = false;
        public bool CrashOnTick = false;
        public bool CrashOnStop = false;
        public volatile bool StopRequested = false;

        private volatile bool _startInvoked;
        private volatile bool _stopInvoked;
        private int _tickInvoked;

        public bool StartInvoked
        {
            get => _startInvoked;
            private set => _startInvoked = value;
        }

        public int TickInvoked => Volatile.Read(ref _tickInvoked);

        public bool StopInvoked
        {
            get => _stopInvoked;
            private set => _stopInvoked = value;
        }
        
        
        public virtual bool LogicStarted(TLogicDriverCtl driver)
        {
            StartInvoked = true;
            if (ErrorOnStart)
            {
                return false;
            }
            if (CrashOnStart)
            {
                throw new Exception("Crash on start");
            }
            return true;
        }

        public void LogicTick(TLogicDriverCtl driver)
        {
            int tickInvoked = Interlocked.Increment(ref _tickInvoked);
            if (CrashOnTick)
            {
                throw new Exception("Crash on tick");
            }
            if (StopRequested || tickInvoked >= TicksCount)
            {
                driver.Stop();
            }
        }

        public void LogicStopped()
        {
            StopInvoked = true;
            if (CrashOnStop)
            {
                throw new Exception("Crash on stop");
            }
        }
    }
    
    public class PeriodicTestLogic : PeriodicLikeTestLogic<IPeriodicLogicDriverCtl>, IPeriodicLogic
    {
        public TimeSpan? ObservedPeriod { get; private set; }

        public override bool LogicStarted(IPeriodicLogicDriverCtl driver)
        {
            ObservedPeriod = driver.Period;
            return base.LogicStarted(driver);
        }
    }
    
    public class SemiPeriodicTestLogic : PeriodicLikeTestLogic<ISemiPeriodicLogicDriverCtl>, ISemiPeriodicLogic
    {
        public TimeSpan TickDelay { get; init; } = TimeSpan.FromMilliseconds(13);

        TimeSpan ISemiPeriodicLogic.LogicTick(ISemiPeriodicLogicDriverCtl driver)
        {
            LogicTick(driver);
            return TickDelay;
        }
    }
    
    public class NonPeriodicTestLogic : PeriodicLikeTestLogic<INonPeriodicLogicDriverCtl>, INonPeriodicLogic
    {
        public override bool LogicStarted(INonPeriodicLogicDriverCtl driver)
        {
            bool res = base.LogicStarted(driver);
            Task.Run(async () =>
            {
                await Task.Delay(10);
                driver.RequestInvocation();
            });
            return res;
        }

        void INonPeriodicLogic.LogicTick(INonPeriodicLogicDriverCtl driver)
        {
            LogicTick(driver);
            Task.Run(async () =>
            {
                await Task.Delay(10);
                driver.RequestInvocation();
            });
        }
    }
}