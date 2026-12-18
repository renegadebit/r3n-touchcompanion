// TouchCompanion - floating touchscreen buttons for Windows games
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TouchCompanion
{
    internal static class Native
    {
        [StructLayout(LayoutKind.Sequential)] internal struct INPUT { public uint type; public UNION data; }
        [StructLayout(LayoutKind.Explicit)] internal struct UNION
        {
            [FieldOffset(0)] public MOUSEINPUT mouse;
            [FieldOffset(0)] public KEYBDINPUT key;
        }
        [StructLayout(LayoutKind.Sequential)] internal struct MOUSEINPUT { public int dx, dy; public uint mouseData, flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] internal struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] internal struct TOUCHINPUT { public int x, y; public IntPtr source; public uint id, flags, mask, time; public UIntPtr extra; public uint width, height; }
        [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)] internal struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] internal struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] internal struct BLENDFUNCTION { public byte op, flags, alpha, format; }

        [DllImport("user32.dll", SetLastError = true)] internal static extern uint SendInput(uint count, INPUT[] inputs, int size);
        [DllImport("user32.dll")] internal static extern uint MapVirtualKey(uint key, uint type);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll")] internal static extern bool RegisterTouchWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] internal static extern bool GetTouchInputInfo(IntPtr handle, int count, [In, Out] TOUCHINPUT[] inputs, int size);
        [DllImport("user32.dll")] internal static extern bool CloseTouchInputHandle(IntPtr handle);
        [DllImport("user32.dll")] internal static extern IntPtr GetMessageExtraInfo();
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dstDc, ref POINT dst, ref SIZE size, IntPtr srcDc, ref POINT src, int key, ref BLENDFUNCTION blend, int flags);
        [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] internal static extern bool GetPointerType(uint pointerId, out uint type);
        [DllImport("user32.dll")] internal static extern bool SetWindowFeedbackSetting(IntPtr hwnd, int feedback, uint flags, uint size, ref int config);
        [DllImport("dwmapi.dll")] internal static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    }

    // Owns every synthetic key-down, including short taps, so each can be released.
    // Held keys are grouped by owner (one per on-screen button).
    internal sealed class InputController
    {
        private sealed class Held { internal Keys[] Keys; internal DateTime Until; }
        private readonly Dictionary<string, Held> held = new Dictionary<string, Held>();
        internal bool ScanCodes = true;
        internal IntPtr Target;
        internal string Error = "";

        internal bool HasHeld { get { return held.Count > 0; } }
        internal bool IsHeld(string owner) { return held.ContainsKey(owner); }

        private uint Send(Native.INPUT[] events)
        {
            if (events.Length == 0) return 0;
            uint sent = Native.SendInput((uint)events.Length, events, Marshal.SizeOf(typeof(Native.INPUT)));
            if (sent != events.Length) Error = "Input blocked (" + Marshal.GetLastWin32Error() + ")";
            return sent;
        }

        private static bool Extended(Keys k)
        {
            switch (k)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                case Keys.Insert: case Keys.Delete: case Keys.Home: case Keys.End: case Keys.PageUp: case Keys.PageDown:
                case Keys.RControlKey: case Keys.RMenu: case Keys.LWin: case Keys.RWin: case Keys.Apps:
                case Keys.Divide: case Keys.NumLock:
                    return true;
            }
            return false;
        }

        private Native.INPUT Key(Keys key, bool up)
        {
            Native.INPUT i = new Native.INPUT(); i.type = 1;
            i.data.key.vk = ScanCodes ? (ushort)0 : (ushort)key;
            i.data.key.scan = (ushort)Native.MapVirtualKey((uint)key, 0);
            i.data.key.flags = (ScanCodes ? 8u : 0u) | (up ? 2u : 0u) | (Extended(key) ? 1u : 0u);
            return i;
        }

        private bool HeldByOther(Keys k, string except)
        {
            foreach (KeyValuePair<string, Held> kv in held)
                if (kv.Key != except && Array.IndexOf(kv.Value.Keys, k) >= 0) return true;
            return false;
        }

        // Presses a chord, modifiers first. hold=false releases it after about 70 ms.
        internal bool Press(string owner, Keys[] chord, bool hold)
        {
            if (held.ContainsKey(owner)) return true;
            List<Keys> fresh = new List<Keys>();
            foreach (Keys k in chord) if (!HeldByOther(k, owner)) fresh.Add(k);
            Native.INPUT[] ev = new Native.INPUT[fresh.Count];
            for (int n = 0; n < ev.Length; n++) ev[n] = Key(fresh[n], false);
            uint sent = Send(ev);
            Held h = new Held();
            if (sent < ev.Length)
            {
                // Release whatever did go down on the next tick.
                if (sent > 0) { h.Keys = fresh.GetRange(0, (int)sent).ToArray(); h.Until = DateTime.UtcNow; held[owner] = h; }
                return false;
            }
            h.Keys = fresh.ToArray();
            h.Until = hold ? DateTime.MaxValue : DateTime.UtcNow.AddMilliseconds(70);
            held[owner] = h;
            return true;
        }

        internal bool Release(string owner)
        {
            Held h;
            if (!held.TryGetValue(owner, out h)) return true;
            List<Native.INPUT> ev = new List<Native.INPUT>();
            for (int n = h.Keys.Length - 1; n >= 0; n--) if (!HeldByOther(h.Keys[n], owner)) ev.Add(Key(h.Keys[n], true));
            if (ev.Count == 0 || Send(ev.ToArray()) == ev.Count) { held.Remove(owner); return true; }
            h.Until = DateTime.UtcNow; // retried by Tick
            return false;
        }

        internal void ReleaseAll() { foreach (string owner in new List<string>(held.Keys)) Release(owner); }

        internal void Tick()
        {
            if (Target != IntPtr.Zero && Native.GetForegroundWindow() != Target) { ReleaseAll(); Target = IntPtr.Zero; }
            DateTime now = DateTime.UtcNow;
            foreach (KeyValuePair<string, Held> kv in new List<KeyValuePair<string, Held>>(held))
                if (kv.Value.Until <= now) Release(kv.Key);
        }

        private static Native.INPUT Move(Point point)
        {
            Rectangle v = SystemInformation.VirtualScreen;
            Native.INPUT i = new Native.INPUT();
            i.data.mouse.dx = (int)Math.Round((point.X - v.Left) * 65535.0 / Math.Max(1, v.Width - 1));
            i.data.mouse.dy = (int)Math.Round((point.Y - v.Top) * 65535.0 / Math.Max(1, v.Height - 1));
            i.data.mouse.flags = 0xC001; // MOVE | ABSOLUTE | VIRTUALDESK
            return i;
        }

        // Windows routes wheel events to the window under the pointer, so briefly move it there.
        internal bool Wheel(int delta, Point destination)
        {
            Point previous = Cursor.Position;
            Native.INPUT wheel = new Native.INPUT();
            wheel.data.mouse.flags = 0x800;
            wheel.data.mouse.mouseData = unchecked((uint)delta);
            return Send(new Native.INPUT[] { Move(destination), wheel, Move(previous) }) == 3;
        }
    }
}
