namespace Operarius.Tests
{
    internal sealed class LogicDriverTestObserver<TLogicDriverCtl>
        where TLogicDriverCtl : class, ILogicDriverCtl
    {
        private readonly object _lock = new();
        private readonly List<StopTracker> _stopTrackers = new();
        private readonly List<Exception> _errors = new();
        private int _totalStopCount;

        public LogicDriverTestObserver(ILogicDriver<TLogicDriverCtl> driver)
        {
            driver.LogicStopped += OnLogicStopped;
            driver.ErrorStream += OnError;
        }

        public IReadOnlyList<Exception> Errors
        {
            get
            {
                lock (_lock)
                {
                    return _errors.ToArray();
                }
            }
        }

        public int TotalStopCount
        {
            get
            {
                lock (_lock)
                {
                    return _totalStopCount;
                }
            }
        }

        public Task WaitForLogicStopped(ILogic<TLogicDriverCtl> logic)
        {
            lock (_lock)
            {
                return GetOrCreateTracker(logic).Stopped.Task;
            }
        }

        public int GetStopCount(ILogic<TLogicDriverCtl> logic)
        {
            lock (_lock)
            {
                foreach (var tracker in _stopTrackers)
                {
                    if (ReferenceEquals(tracker.Logic, logic))
                    {
                        return tracker.Count;
                    }
                }
                return 0;
            }
        }

        private void OnLogicStopped(ILogic<TLogicDriverCtl> logic)
        {
            lock (_lock)
            {
                _totalStopCount++;
                var tracker = GetOrCreateTracker(logic);
                tracker.Count++;
                tracker.Stopped.TrySetResult(true);
            }
        }

        private void OnError(Exception exception)
        {
            lock (_lock)
            {
                _errors.Add(exception);
            }
        }

        private StopTracker GetOrCreateTracker(ILogic<TLogicDriverCtl> logic)
        {
            foreach (var tracker in _stopTrackers)
            {
                if (ReferenceEquals(tracker.Logic, logic))
                {
                    return tracker;
                }
            }

            var newTracker = new StopTracker(logic);
            _stopTrackers.Add(newTracker);
            return newTracker;
        }

        private sealed class StopTracker
        {
            public StopTracker(ILogic<TLogicDriverCtl> logic)
            {
                Logic = logic;
            }

            public ILogic<TLogicDriverCtl> Logic { get; }

            public TaskCompletionSource<bool> Stopped { get; } =
                new(TaskCreationOptions.RunContinuationsAsynchronously);

            public int Count { get; set; }
        }
    }
}
