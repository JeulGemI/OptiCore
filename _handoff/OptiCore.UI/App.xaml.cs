using System.Windows;
using System.Windows.Threading;
using OptiCore.Core;
using OptiCore.Models.Constants;

using OptiCore.UI.Views.Dialogs;
namespace OptiCore.UI;

/// <summary>
/// OptiCore WPF 애플리케이션 진입점.
/// </summary>
/// <remarks>
/// [긴급 패치] 미처리 예외 핸들러에서 SafeShutdown을 호출하면,
/// 예외를 처리(e.Handled=true)했음에도 앱이 서비스 정리 상태로 들어가
/// 이후 UI 조작이 무효화되거나 강제 종료되는 문제가 있었다.
/// 이제 예외 핸들러는 로그 + 사용자 안내만 담당하고,
/// 실제 정리는 OnExit/OnClosing에서만 수행한다.
/// </remarks>
public partial class App : Application
{
    private SingleInstanceMutex? _singleInstanceMutex;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            _singleInstanceMutex = new SingleInstanceMutex(GlobalConstants.SingleInstanceMutexName);
            if (!_singleInstanceMutex.Acquire())
            {
                OptiCore.Core.RestoreEvent.Signal();
                Shutdown(0);
                return;
            }
        }
        catch (Exception ex)
        {
            try { OptiCore.Services.Logging.LogService.Instance.Write("[앱] 단일 인스턴스 예외: " + ex.Message); }
            catch { /* 무시 */ }
        }

        base.OnStartup(e);

        try
        {
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            OptiCoreDialog.ShowInfo(null, "OptiCore 시작 실패", "메인 창 생성 중 치명적 오류가 발생했습니다.\n\n" + ex);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // ★ 실제 정리는 여기서만 수행 (예외 핸들러에서는 절대 호출하지 않음)
        try
        {
            if (MainWindow is MainWindow mw) mw.SafeShutdown();
        }
        catch { /* 무시 */ }

        try { _singleInstanceMutex?.Dispose(); } catch { /* 무시 */ }

        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // 예외를 처리 상태로 만들어 앱은 계속 실행되게 한다.
        e.Handled = true;

        // ★ 로그만 남긴다. SafeShutdown 절대 호출 금지.
        try
        {
            OptiCore.Services.Logging.LogService.Instance.Write(
                "[미처리 예외 - Dispatcher]\n" + e.Exception);
        }
        catch { /* 무시 */ }

        // ★ 사용자 안내만 (앱은 계속 실행)
        try
        {
            OptiCoreDialog.ShowInfo(null, "예기치 못한 오류 (계속 실행됨)", "처리되지 않은 오류가 발생했지만 프로그램은 계속 실행됩니다.\n\n" +
                "오류: " + e.Exception.GetType().Name + "\n" +
                "메시지: " + e.Exception.Message + "\n\n" +
                "자세한 내용은 로그에 기록되었습니다.");
        }
        catch { /* 무시 */ }
    }

    private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        // ★ 로그만. SafeShutdown 절대 호출 금지.
        try
        {
            OptiCore.Services.Logging.LogService.Instance.Write(
                "[미처리 예외 - AppDomain]\n" + (e.ExceptionObject?.ToString() ?? "(알 수 없음)"));
        }
        catch { /* 무시 */ }
    }
}