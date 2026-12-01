using System;
using System.Threading;
using System.Windows.Forms;

namespace Win11EasyConfig.App;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        // 单实例：调整项写入是全局副作用，多开会导致状态互相覆盖。
        using var mutex = new Mutex(
            initiallyOwned: true,
            name: "Win11EasyConfig.SingleInstance",
            out bool createdNew);

        if (!createdNew)
        {
            MessageBox.Show(
                "Windows11轻松设置已在运行。",
                "Win11EasyConfig",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return 0;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }
}
