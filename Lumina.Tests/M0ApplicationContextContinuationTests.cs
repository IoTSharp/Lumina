using System.ComponentModel;
using System.Runtime.ExceptionServices;
using Lumina.Forms;
using Xunit;

namespace Lumina.Tests;

[Collection(ControlFocusCollection.Name)]
public sealed class M0ApplicationContextContinuationTests
{
    [Fact]
    public void Run_ContextWithoutMainFormAcceptsExitDuringStartup()
    {
        bool previousAutoInstall = WindowsFormsSynchronizationContext.AutoInstall;
        WindowsFormsSynchronizationContext.AutoInstall = false;

        using var context = new ApplicationContext();
        using var runEntered = new ManualResetEventSlim();
        using var completed = new ManualResetEventSlim();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            bool previousThreadAutoInstall = WindowsFormsSynchronizationContext.AutoInstall;
            try
            {
                WindowsFormsSynchronizationContext.AutoInstall = false;
                runEntered.Set();
                Application.Run(context);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                completed.Set();
                WindowsFormsSynchronizationContext.AutoInstall = previousThreadAutoInstall;
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        Exception? exitFailure = null;
        Thread? requester = null;

        try
        {
            thread.Start();
            Assert.True(runEntered.Wait(TimeSpan.FromSeconds(5)), "The no-main-form loop did not start.");

            requester = new Thread(() =>
            {
                for (int attempt = 0; attempt < 64 && !completed.IsSet; attempt++)
                {
                    try
                    {
                        context.ExitThread();
                    }
                    catch (Exception exception)
                    {
                        exitFailure = exception;
                        return;
                    }

                    Thread.Sleep(1);
                }
            })
            {
                IsBackground = true
            };
            requester.Start();
            Assert.True(requester.Join(TimeSpan.FromSeconds(5)), "The cross-thread startup exit request did not complete.");

            if (thread.IsAlive)
            {
                context.ExitThread();
            }
            Assert.True(thread.Join(TimeSpan.FromSeconds(5)), "The no-main-form loop did not exit.");
            ThrowIfFailed(exitFailure);
            ThrowIfFailed(failure);
        }
        finally
        {
            if (requester is { IsAlive: true })
            {
                Assert.True(requester.Join(TimeSpan.FromSeconds(5)), "The cross-thread startup cleanup request did not stop.");
            }

            if (thread.IsAlive)
            {
                context.ExitThread();
                if (!thread.Join(TimeSpan.FromSeconds(1)))
                {
                    context.ExitThread();
                    Assert.True(thread.Join(TimeSpan.FromSeconds(4)), "The no-main-form cleanup loop did not exit.");
                }
            }

            WindowsFormsSynchronizationContext.AutoInstall = previousAutoInstall;
        }
    }

    [Fact]
    public void IndependentContextLoopsCanExitWithoutAffectingEachOther()
    {
        bool previousAutoInstall = WindowsFormsSynchronizationContext.AutoInstall;
        WindowsFormsSynchronizationContext.AutoInstall = false;
        using var first = new LoopRunner();
        using var second = new LoopRunner();

        try
        {
            first.Start();
            second.Start();

            Assert.True(first.Ready.Wait(TimeSpan.FromSeconds(5)), "The first UI loop did not reach its idle boundary.");
            Assert.True(second.Ready.Wait(TimeSpan.FromSeconds(5)), "The second UI loop did not reach its idle boundary.");
            Assert.True(first.AllowQuit);
            Assert.True(second.AllowQuit);

            first.Context.ExitThread();
            Assert.True(first.Join(), "The first UI loop did not exit.");
            Assert.False(second.Join(TimeSpan.Zero));

            second.Context.ExitThread();
            Assert.True(second.Join(), "The second UI loop did not exit.");
            ThrowIfFailed(first.Failure);
            ThrowIfFailed(second.Failure);
        }
        finally
        {
            first.Stop();
            second.Stop();
            WindowsFormsSynchronizationContext.AutoInstall = previousAutoInstall;
        }
    }

    [Fact]
    public void ExternalHostCallbackIsThreadLocalDuringAnotherManagedLoop()
    {
        bool previousAutoInstall = WindowsFormsSynchronizationContext.AutoInstall;
        WindowsFormsSynchronizationContext.AutoInstall = false;
        using var managedLoop = new LoopRunner();
        using var hostReady = new ManualResetEventSlim();
        using var hostRelease = new ManualResetEventSlim();
        Exception? hostFailure = null;
        bool hostMessageLoop = false;
        bool hostAllowQuit = true;
        Thread? hostThread = null;

        try
        {
            managedLoop.Start();
            Assert.True(managedLoop.Ready.Wait(TimeSpan.FromSeconds(5)), "The managed UI loop did not reach its idle boundary.");

            hostThread = new Thread(() =>
            {
                try
                {
                    Application.RegisterMessageLoop(() => true);
                    hostMessageLoop = Application.MessageLoop;
                    hostAllowQuit = Application.AllowQuit;
                    hostReady.Set();
                    _ = hostRelease.Wait(TimeSpan.FromSeconds(5));
                }
                catch (Exception exception)
                {
                    hostFailure = exception;
                    hostReady.Set();
                }
                finally
                {
                    Application.UnregisterMessageLoop();
                }
            })
            {
                IsBackground = true
            };
            hostThread.Start();

            Assert.True(hostReady.Wait(TimeSpan.FromSeconds(5)), "The external-host probe did not register its callback.");
            Assert.True(hostMessageLoop);
            // AllowQuit remains process-level while an owned main loop exists.
            Assert.True(hostAllowQuit);
            Assert.False(Application.MessageLoop);

            hostRelease.Set();
            Assert.True(hostThread.Join(TimeSpan.FromSeconds(5)), "The external-host probe did not stop.");
            ThrowIfFailed(hostFailure);
        }
        finally
        {
            hostRelease.Set();
            if (hostThread is { IsAlive: true })
            {
                Assert.True(hostThread.Join(TimeSpan.FromSeconds(5)), "The external-host cleanup probe did not stop.");
            }
            managedLoop.Stop();
            WindowsFormsSynchronizationContext.AutoInstall = previousAutoInstall;
        }
    }

    [Fact]
    public void CancelledMainFormClosingDoesNotSignalContextExit()
    {
        bool previousAutoInstall = WindowsFormsSynchronizationContext.AutoInstall;
        WindowsFormsSynchronizationContext.AutoInstall = false;
        try
        {
            using var form = new HandlelessForm();
            using var context = new ApplicationContext(form);
            int exitCount = 0;
            context.ThreadExit += (_, _) => exitCount++;

            form.CancelClosing = true;
            Assert.True(form.RaiseFormClosing());
            Assert.Equal(0, exitCount);

            form.CancelClosing = false;
            Assert.False(form.RaiseFormClosing());
            Assert.Equal(0, exitCount);

            form.RaiseFormClosed();
            form.RaiseHandleDestroyed();
            Assert.Equal(1, exitCount);
        }
        finally
        {
            WindowsFormsSynchronizationContext.AutoInstall = previousAutoInstall;
        }
    }

    private static void ThrowIfFailed(Exception? failure)
    {
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private sealed class LoopRunner : IDisposable
    {
        private readonly EventHandler _idleHandler;
        private readonly Thread _thread;

        internal LoopRunner()
        {
            Context = new ApplicationContext();
            Ready = new ManualResetEventSlim();
            _idleHandler = (_, _) =>
            {
                AllowQuit = Application.AllowQuit;
                Ready.Set();
            };
            _thread = new Thread(Run)
            {
                IsBackground = true
            };
            _thread.SetApartmentState(ApartmentState.STA);
        }

        internal ApplicationContext Context { get; }
        internal ManualResetEventSlim Ready { get; }
        internal bool AllowQuit { get; private set; }
        internal Exception? Failure { get; private set; }

        internal void Start() => _thread.Start();

        internal bool Join(TimeSpan? timeout = null)
            => _thread.Join(timeout ?? TimeSpan.FromSeconds(5));

        internal void Stop()
        {
            if (!_thread.IsAlive)
            {
                return;
            }

            Context.ExitThread();
            if (!Join(TimeSpan.FromSeconds(1)))
            {
                Context.ExitThread();
                Assert.True(Join(TimeSpan.FromSeconds(4)), "A UI loop cleanup request did not complete.");
            }
        }

        public void Dispose()
        {
            Stop();
            Context.Dispose();
            Ready.Dispose();
        }

        private void Run()
        {
            bool previousThreadAutoInstall = WindowsFormsSynchronizationContext.AutoInstall;
            try
            {
                WindowsFormsSynchronizationContext.AutoInstall = false;
                Application.Idle += _idleHandler;
                Application.Run(Context);
            }
            catch (Exception exception)
            {
                Failure = exception;
                Ready.Set();
            }
            finally
            {
                Application.Idle -= _idleHandler;
                WindowsFormsSynchronizationContext.AutoInstall = previousThreadAutoInstall;
            }
        }
    }

    private sealed class HandlelessForm : Form
    {
        internal bool CancelClosing { get; set; }

        internal bool RaiseFormClosing()
        {
            var e = new FormClosingEventArgs(CloseReason.UserClosing)
            {
                Cancel = CancelClosing
            };
            OnFormClosing(e);
            return e.Cancel;
        }

        internal void RaiseFormClosed()
            => OnFormClosed(new FormClosedEventArgs(CloseReason.UserClosing));

        internal void RaiseHandleDestroyed()
            => OnHandleDestroyed(EventArgs.Empty);
    }
}
