namespace Operarius.Tests
{
    public abstract class LogicDriverTester<TStartTickStop, TDriverCtl>
        where TDriverCtl : class, ILogicDriverCtl
        where TStartTickStop : PeriodicLikeTestLogic<TDriverCtl>, new()
    {
        protected static readonly TimeSpan WaitForStopTimeout = TimeSpan.FromSeconds(10);

        protected abstract ILogicDriverWrapper<TDriverCtl> CreateWrapper();
        
        [Test]
        public Task RunOk()
        {
            return DoTest(() => new TStartTickStop());
        }
        
        [Test]
        public Task RunErrorOnStart()
        {
            return DoTest(() => new TStartTickStop() { ErrorOnStart = true });
        }
        
        [Test]
        public Task RunExceptionOnStart()
        {
            return DoTest(() => new TStartTickStop() { CrashOnStart = true });
        }
        
        [Test]
        public Task RunExceptionOnTick()
        {
            return DoTest(() => new TStartTickStop() { CrashOnTick = true });
        }
        
        [Test]
        public Task RunExceptionOnStop()
        {
            return DoTest(() => new TStartTickStop() { CrashOnStop = true});
        }
        
        [Test]
        public Task RunExceptionOnStartAndStop()
        {
            return DoTest(() => new TStartTickStop() { CrashOnStart = true, CrashOnStop = true});
        }
        
        [Test]
        public Task RunExceptionOnTickAndStop()
        {
            return DoTest(() => new TStartTickStop() { CrashOnTick = true, CrashOnStop = true});
        }

        private Task DoTest(Func<TStartTickStop> logicFactory)
        {
            return RunWithWrapper(wrapper => DoTest(logicFactory(), wrapper));
        }

        protected async Task RunWithWrapper(Func<ILogicDriverWrapper<TDriverCtl>, Task> body)
        {
            var wrapper = CreateWrapper();
            await wrapper.WaitForStart();
            try
            {
                await body(wrapper);
            }
            finally
            {
                await wrapper.WaitForFinish();
            }
        }

        private async Task DoTest(
            PeriodicLikeTestLogic<TDriverCtl> logic,
            ILogicDriverWrapper<TDriverCtl> wrapper)
        {
            var driver = wrapper.Driver;
            List<Exception> exceptions = new List<Exception>();
            
            driver.ErrorStream += ex => exceptions.Add(ex);
            
            TaskCompletionSource tcs = new TaskCompletionSource();
            driver.LogicStopped += l => tcs.SetResult();

            var startResult = driver.Start(logic);

            if (logic.ErrorOnStart || logic.CrashOnStart)
            {
                if (logic.ErrorOnStart)
                {
                    Assert.That(startResult, Is.EqualTo(LogicStartResult.FailedToStart));
                    Assert.That(exceptions.Count, Is.EqualTo(0));
                    Assert.That(logic.StartInvoked, Is.EqualTo(true));
                    Assert.That(logic.TickInvoked, Is.EqualTo(0));
                    Assert.That(logic.StopInvoked, Is.EqualTo(true));
                }
                else if (logic.CrashOnStart)
                {
                    Assert.That(startResult, Is.EqualTo(LogicStartResult.FailedToStart));
                    Assert.That(exceptions.Count, Is.EqualTo(logic.CrashOnStop ? 2 : 1));
                    Assert.That(logic.StartInvoked, Is.EqualTo(true));
                    Assert.That(logic.TickInvoked, Is.EqualTo(0));
                    Assert.That(logic.StopInvoked, Is.EqualTo(true));
                }

                await FinishDriver(wrapper, logic);
                return;
            }

            Assert.That(startResult, Is.EqualTo(LogicStartResult.Success));
            
            await tcs.Task.WaitAsync(WaitForStopTimeout);
            await FinishDriver(wrapper, logic);
            
            Assert.That(logic.StopInvoked, Is.EqualTo(true));
            
            if (logic.CrashOnTick && logic.CrashOnStop)
            {
                Assert.That(exceptions.Count, Is.EqualTo(2));
                Assert.That(logic.TickInvoked, Is.EqualTo(1));
            }
            else if (logic.CrashOnTick)
            {
                Assert.That(exceptions.Count, Is.EqualTo(1));
                Assert.That(logic.TickInvoked, Is.EqualTo(1));
            }
            else if (logic.CrashOnStop)
            {
                Assert.That(exceptions.Count, Is.EqualTo(1));
                Assert.That(logic.TickInvoked, Is.EqualTo(logic.TicksCount));
            }
            else
            {
                Assert.That(exceptions.Count, Is.EqualTo(0));
                Assert.That(logic.TickInvoked, Is.EqualTo(logic.TicksCount));
            }
        }

        private static async Task FinishDriver(
            ILogicDriverWrapper<TDriverCtl> wrapper,
            PeriodicLikeTestLogic<TDriverCtl> logic)
        {
            int tickInvoked = logic.TickInvoked;
            await wrapper.WaitForFinish();
            Assert.That(logic.TickInvoked, Is.EqualTo(tickInvoked));
        }
    }
}
