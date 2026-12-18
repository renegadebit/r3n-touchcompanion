// TouchCompanion - floating touchscreen buttons for Windows games
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Threading;
using System.Windows.Forms;

namespace TouchCompanion
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\TouchCompanion.Prototype", out created))
            {
                if (!created) return;
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Overlay overlay = null;
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    if (overlay != null) overlay.Notice("Error: " + e.Exception.Message);
                };
                try
                {
                    overlay = new Overlay();
                    Application.Run(overlay);
                }
                catch (Exception e)
                {
                    MessageBox.Show("TouchCompanion couldn't start:\n\n" + e.Message,
                        "R3N TouchCompanion", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
