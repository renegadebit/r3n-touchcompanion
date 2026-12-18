// TouchCompanion - floating touchscreen buttons for Windows games
// Copyright (C) 2026 R3N
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TouchCompanion
{
    internal static class ImageFile
    {
        // Loads a copy so the file is not locked. Null if missing or unreadable.
        internal static Bitmap Load(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                if (string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase))
                    using (Icon ic = new Icon(path, 256, 256)) return ic.ToBitmap();
                using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(path)))
                using (Image img = Image.FromStream(ms))
                    return new Bitmap(img);
            }
            catch { return null; }
        }
    }

    // Optional diagnostics: hub menu > "Log touch input" writes what Windows delivers to input.log.
    internal static class InputLog
    {
        internal static bool Enabled;
        internal static string FilePath { get { return Path.Combine(Paths.Root, "input.log"); } }
        internal static void Write(string text)
        {
            if (!Enabled) return;
            try
            {
                FileInfo f = new FileInfo(FilePath);
                if (f.Exists && f.Length > 512 * 1024) f.Delete();
                File.AppendAllText(FilePath, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + text + "\r\n");
            }
            catch { }
        }
    }

    internal static class TouchMouse
    {
        // Mouse messages that Windows generates from a finger touch ("promoted" input).
        internal static bool IsPromoted(int msg)
        {
            return msg >= 0x200 && msg <= 0x209 && (unchecked((ulong)Native.GetMessageExtraInfo().ToInt64()) & 0xFFFFFF00UL) == 0xFF515700UL;
        }
    }

    internal static class Layered
    {
        internal const int ExStyle = 0x00080000 | 0x08000000 | 0x00000080; // LAYERED | NOACTIVATE | TOOLWINDOW

        // Per-pixel alpha: fully transparent pixels (outside the circle) pass touches to the game.
        internal static void Update(Form form, Bitmap bmp, Point topLeft, double opacity)
        {
            IntPtr screen = Native.GetDC(IntPtr.Zero), mem = Native.CreateCompatibleDC(screen), hbmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                hbmp = bmp.GetHbitmap(Color.FromArgb(0));
                old = Native.SelectObject(mem, hbmp);
                Native.POINT dst = new Native.POINT { x = topLeft.X, y = topLeft.Y };
                Native.POINT src = new Native.POINT();
                Native.SIZE size = new Native.SIZE { cx = bmp.Width, cy = bmp.Height };
                Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION { op = 0, flags = 0, alpha = (byte)Math.Round(255 * Math.Max(0.1, Math.Min(1, opacity))), format = 1 };
                Native.UpdateLayeredWindow(form.Handle, screen, ref dst, ref size, mem, ref src, 0, ref blend, 2);
            }
            finally
            {
                if (old != IntPtr.Zero) Native.SelectObject(mem, old);
                if (hbmp != IntPtr.Zero) Native.DeleteObject(hbmp);
                Native.DeleteDC(mem);
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
        }

        internal static float Dpi(IntPtr hwnd)
        {
            try { uint d = Native.GetDpiForWindow(hwnd); if (d > 0) return d / 96f; }
            catch (EntryPointNotFoundException) { }
            using (Graphics g = Graphics.FromHwnd(hwnd)) return g.DpiX / 96f;
        }

        // Draws centred text, shrinking until every word fits on a line and all lines fit the box.
        internal static void FitText(Graphics g, string text, string fontName, Color color, RectangleF box, float startPx, float minPx)
        {
            if (string.IsNullOrEmpty(text)) return;
            using (StringFormat f = new StringFormat())
            using (SolidBrush b = new SolidBrush(color))
            {
                f.Alignment = StringAlignment.Center; f.LineAlignment = StringAlignment.Center;
                f.Trimming = StringTrimming.EllipsisCharacter;
                // Prefer one line at a slightly smaller size before wrapping.
                if (text.IndexOf('\n') < 0)
                    for (float px = Math.Max(startPx, 1f); px >= Math.Max(minPx, startPx * 0.62f); px *= 0.92f)
                        using (Font font = new Font(fontName, px, FontStyle.Regular, GraphicsUnit.Pixel))
                            if (g.MeasureString(text, font).Width <= box.Width) { g.DrawString(text, font, b, box, f); return; }
                for (float px = Math.Max(startPx, 1f); ; px *= 0.9f)
                {
                    bool last = px * 0.9f < minPx;
                    using (Font font = new Font(fontName, px, FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        if (last || Fits(g, text, font, box, f)) { g.DrawString(text, font, b, box, f); return; }
                    }
                }
            }
        }

        private static bool Fits(Graphics g, string text, Font font, RectangleF box, StringFormat f)
        {
            foreach (string word in text.Split(' ', '\n'))
                if (word.Length > 0 && g.MeasureString(word, font).Width > box.Width) return false;
            return g.MeasureString(text, font, (int)box.Width, f).Height <= box.Height;
        }

        // Draws an image fitted to the box. With a tint, every pixel takes the tint colour and keeps its own alpha.
        internal static void DrawIcon(Graphics g, Image img, RectangleF box, Color? tint, float alpha)
        {
            float s = Math.Min(box.Width / img.Width, box.Height / img.Height);
            float w = img.Width * s, h = img.Height * s;
            Rectangle r = Rectangle.Round(new RectangleF(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h));
            ColorMatrix m;
            if (tint.HasValue)
            {
                Color c = tint.Value;
                m = new ColorMatrix(new float[][] {
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, alpha * c.A / 255f, 0 },
                    new float[] { c.R / 255f, c.G / 255f, c.B / 255f, 0, 1 } });
            }
            else { m = new ColorMatrix(); m.Matrix33 = alpha; }
            using (ImageAttributes a = new ImageAttributes())
            {
                a.SetColorMatrix(m);
                a.SetWrapMode(WrapMode.TileFlipXY); // no dark fringe at the edges when scaling
                InterpolationMode old = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(img, r, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, a);
                g.InterpolationMode = old;
            }
        }

        internal static GraphicsPath Pill(RectangleF r)
        {
            float d = Math.Min(r.Height, r.Width);
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.Left, r.Top, d, d, 90, 180);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 180);
            p.CloseFigure();
            return p;
        }
    }

    // A round, non-activating, always-on-top window that can be tapped or dragged.
    internal abstract class Bubble : Form
    {
        protected readonly Overlay overlay;
        protected bool IsPressed;
        internal float Dpi = 1f;
        private bool touchActive, mouseDown, dragging, moved;
        private uint touchId;
        private Point startPointer, startLocation;

        protected Bubble(Overlay overlay)
        {
            this.overlay = overlay;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            Size = new Size(4, 4);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= Layered.ExStyle; return p; }
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DisableTouchFeedback();
            Dpi = Layered.Dpi(Handle);
        }

        protected abstract double FracX { get; }
        protected abstract double FracY { get; }
        protected abstract int LogicalSize { get; }
        protected abstract bool CanDrag { get; }
        protected abstract void Draw(Graphics g, int size);
        protected abstract void StorePosition(double x, double y);
        protected virtual void OnPress() { }
        protected virtual void OnRelease(bool inside, bool moved) { }
        protected virtual void OnCancel() { }
        protected float Px(double v) { return (float)(v * Dpi); }

        internal void ShowBubble()
        {
            Point c = FractionToPoint(FracX, FracY);
            Location = new Point(c.X - 2, c.Y - 2);
            if (!Visible) Show();
            Render();
        }

        internal void Render() { RenderAt(FractionToPoint(FracX, FracY)); }

        private void RenderAt(Point centre)
        {
            if (IsDisposed || !IsHandleCreated || !Visible) return;
            int size = Math.Max(24, (int)Math.Round(LogicalSize * Dpi));
            centre = ClampToScreen(centre, size);
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    Draw(g, size);
                }
                Layered.Update(this, bmp, new Point(centre.X - size / 2, centre.Y - size / 2), overlay.Theme.Opacity);
            }
        }

        internal static Point FractionToPoint(double fx, double fy)
        {
            Rectangle p = Screen.PrimaryScreen.Bounds;
            return new Point(p.Left + (int)Math.Round(fx * p.Width), p.Top + (int)Math.Round(fy * p.Height));
        }

        // Uses full screen bounds (not the working area) so buttons can sit over a hidden taskbar in fullscreen games.
        private static Point ClampToScreen(Point c, int size)
        {
            Rectangle a = Screen.FromPoint(c).Bounds;
            int h = size / 2;
            return new Point(Math.Max(a.Left + h, Math.Min(c.X, a.Right - (size - h))), Math.Max(a.Top + h, Math.Min(c.Y, a.Bottom - (size - h))));
        }

        // The real on-screen rectangle. WinForms' Bounds is not updated by UpdateLayeredWindow,
        // so it still holds the initial 4 x 4 size; always ask Windows instead.
        internal Rectangle ScreenRect
        {
            get
            {
                Native.RECT r;
                if (IsHandleCreated && Native.GetWindowRect(Handle, out r)) return Rectangle.FromLTRB(r.left, r.top, r.right, r.bottom);
                return Bounds;
            }
        }

        private Point Centre { get { Rectangle r = ScreenRect; return new Point(r.Left + r.Width / 2, r.Top + r.Height / 2); } }

        private void MoveTo(Point topLeft)
        {
            Native.SetWindowPos(Handle, IntPtr.Zero, topLeft.X, topLeft.Y, 0, 0, 0x0001 | 0x0004 | 0x0010); // NOSIZE | NOZORDER | NOACTIVATE
        }

        internal static void DrawDisc(Graphics g, int size, float ring, Color fill, Color ringColor, bool dashed)
        {
            float inset = Math.Max(1f, ring / 2f + 0.5f);
            RectangleF r = new RectangleF(inset, inset, size - 2 * inset, size - 2 * inset);
            using (SolidBrush b = new SolidBrush(fill)) g.FillEllipse(b, r);
            if (ring > 0.1f)
                using (Pen p = new Pen(ringColor, ring))
                {
                    if (dashed) p.DashStyle = DashStyle.Dash;
                    g.DrawEllipse(p, r);
                }
        }

        private void CommitPosition()
        {
            Point c = ClampToScreen(Centre, ScreenRect.Width);
            Rectangle s = Screen.PrimaryScreen.Bounds;
            StorePosition((c.X - s.Left) / (double)s.Width, (c.Y - s.Top) / (double)s.Height);
        }

        private bool InCircle(Point p)
        {
            Point c = Centre;
            double r = ScreenRect.Width / 2.0 + Px(14), dx = p.X - c.X, dy = p.Y - c.Y; // generous: fingers land off-centre
            return dx * dx + dy * dy <= r * r;
        }

        private void Begin(Point p)
        {
            if (IsPressed) return;
            IsPressed = true; moved = false; dragging = CanDrag;
            startPointer = p; startLocation = ScreenRect.Location;
            OnPress();
            RenderAt(Centre);
        }

        private void Continue(Point p)
        {
            if (!IsPressed) return;
            if (!moved && Math.Abs(p.X - startPointer.X) + Math.Abs(p.Y - startPointer.Y) > Px(18)) moved = true; // fingers wobble; below this a touch is a tap, not a drag
            if (dragging && moved) MoveTo(new Point(startLocation.X + p.X - startPointer.X, startLocation.Y + p.Y - startPointer.Y));
        }

        private void End(Point p)
        {
            if (!IsPressed) return;
            IsPressed = false;
            bool inside = InCircle(p), wasDrag = dragging && moved;
            InputLog.Write(Name + " end inside=" + inside + " moved=" + moved);
            dragging = false;
            if (wasDrag) CommitPosition();
            OnRelease(inside, moved);
            if (!IsDisposed) Render();
        }

        internal void CancelInput()
        {
            touchActive = false; mouseDown = false;
            if (!IsPressed) return;
            IsPressed = false;
            bool wasDrag = dragging && moved;
            dragging = false;
            if (wasDrag) CommitPosition();
            OnCancel();
            if (!IsDisposed) Render();
        }

        // Touch and pen arrive as native pointer messages (Windows 8+). Each circle gets its own
        // contacts, so several buttons can be held at once. Handling them (returning 0) also stops
        // Windows generating a mouse click from the touch, so one tap is exactly one action.
        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x21:  // WM_MOUSEACTIVATE
                case 0x24B: // WM_POINTERACTIVATE
                    m.Result = new IntPtr(3); return; // never take focus from the game
                case 0x245: // WM_POINTERUPDATE
                case 0x246: // WM_POINTERDOWN
                case 0x247: // WM_POINTERUP
                    if (HandlePointer(m.Msg, m.WParam, m.LParam)) { m.Result = IntPtr.Zero; return; }
                    break;
                case 0x24C: // WM_POINTERCAPTURECHANGED
                    if (touchActive && (uint)(m.WParam.ToInt64() & 0xFFFF) == touchId)
                    {
                        InputLog.Write(Name + " capture lost id=" + touchId);
                        CancelInput();
                    }
                    m.Result = IntPtr.Zero; return;
                case 0x2CC: // WM_TABLET_QUERYSYSTEMGESTURESTATUS: no press-and-hold, flicks or tap feedback
                    m.Result = new IntPtr(0x1 | 0x8 | 0x10 | 0x10000 | 0x80000 | 0x100000); return;
                case 0x2E0: // WM_DPICHANGED
                    Dpi = (m.WParam.ToInt32() & 0xffff) / 96f;
                    RenderAt(Centre);
                    m.Result = IntPtr.Zero; return;
            }
            if (TouchMouse.IsPromoted(m.Msg)) { m.Result = IntPtr.Zero; return; }
            base.WndProc(ref m);
        }

        private bool HandlePointer(int msg, IntPtr wParam, IntPtr lParam)
        {
            long w = wParam.ToInt64(), l = lParam.ToInt64();
            uint id = (uint)(w & 0xFFFF), flags = (uint)((w >> 16) & 0xFFFF), type;
            if (!Native.GetPointerType(id, out type) || type == 4) return false; // mouse: handled by mouse messages
            Point p = new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF));
            if (msg != 0x245) InputLog.Write(Name + (msg == 0x246 ? " DOWN" : " UP") + " id=" + id + " flags=0x" + flags.ToString("x") + " at " + p.X + "," + p.Y + " active=" + touchActive + " pressed=" + IsPressed);
            if (msg == 0x246)
            {
                // A new finger always wins: never stay stuck waiting for an "up" that was lost.
                if (touchActive || IsPressed) CancelInput();
                touchActive = true; touchId = id;
                Begin(p);
            }
            else if (touchActive && id == touchId)
            {
                if ((flags & 0x8000) != 0) { InputLog.Write(Name + " cancelled by Windows"); CancelInput(); }
                else if (msg == 0x245) Continue(p);
                else { touchActive = false; End(p); }
            }
            return true;
        }

        // Turns off Windows' own touch visuals and gesture detection for this circle.
        private void DisableTouchFeedback()
        {
            try
            {
                int off = 0;
                foreach (int feedback in new int[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 })
                    Native.SetWindowFeedbackSetting(Handle, feedback, 0, 4, ref off);
            }
            catch (EntryPointNotFoundException) { }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && !touchActive) { mouseDown = true; Capture = true; Begin(Cursor.Position); }
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (mouseDown) Continue(Cursor.Position); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && mouseDown) { mouseDown = false; End(Cursor.Position); if (!IsDisposed) Capture = false; }
        }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture && mouseDown) CancelInput(); }
    }

    internal sealed class GameButton : Bubble
    {
        internal readonly ButtonDef Def;
        internal readonly int Index;
        internal readonly string Id;
        internal bool ShownActive;

        internal GameButton(Overlay o, ButtonDef def, int index) : base(o) { Def = def; Index = index; Id = "button" + index; Text = def.Label; Name = "[" + def.Label + "]"; }

        protected override double FracX { get { return Def.X; } }
        protected override double FracY { get { return Def.Y; } }
        protected override int LogicalSize { get { return Def.Size; } }
        protected override bool CanDrag { get { return overlay.EditMode; } }
        protected override void StorePosition(double x, double y) { Def.X = x; Def.Y = y; overlay.ButtonMoved(); }
        protected override void OnPress() { overlay.ButtonDown(this); }
        protected override void OnRelease(bool inside, bool moved) { overlay.ButtonUp(this, inside, moved); }
        protected override void OnCancel() { overlay.ButtonCancel(this); }

        protected override void Draw(Graphics g, int size)
        {
            Theme t = overlay.Theme;
            bool active = overlay.IsActive(this), off = !overlay.ControlsEnabled && !overlay.EditMode;
            Color fill = IsPressed ? t.Pressed : active ? t.Active : (Def.Fill.HasValue ? Def.Fill.Value : t.Fill);
            if (fill.A < 8) fill = Color.FromArgb(8, fill); // keep the centre tappable
            Color text = off ? t.Disabled : active ? t.ActiveText : (Def.TextColor.HasValue ? Def.TextColor.Value : t.Text);
            DrawDisc(g, size, Px(t.RingWidth), fill, t.Ring, overlay.EditMode);
            Bitmap icon = overlay.GetIcon(Def);
            if (icon == null)
            {
                float inset = size * 0.15f;
                Layered.FitText(g, Def.Label, t.FontName, text, new RectangleF(inset, inset, size - 2 * inset, size - 2 * inset), size * 0.22f, Px(7));
                return;
            }
            RectangleF box = Def.ShowLabel
                ? new RectangleF(size * 0.27f, size * 0.17f, size * 0.46f, size * 0.42f)
                : new RectangleF(size * 0.23f, size * 0.23f, size * 0.54f, size * 0.54f);
            Layered.DrawIcon(g, icon, box, Def.IconTint ? (Color?)text : null, off ? 0.45f : 1f);
            if (Def.ShowLabel)
                Layered.FitText(g, Def.Label, t.FontName, text, new RectangleF(size * 0.15f, size * 0.6f, size * 0.7f, size * 0.22f), size * 0.15f, Px(6));
        }
    }

    // The TC hub: tap for the menu, drag to move. Always draggable.
    internal sealed class Hub : Bubble
    {
        internal Hub(Overlay o) : base(o) { Text = "TouchCompanion"; Name = "[hub]"; }

        protected override double FracX { get { return overlay.Settings.HubX; } }
        protected override double FracY { get { return overlay.Settings.HubY; } }
        protected override int LogicalSize { get { return overlay.Theme.HubSize; } }
        protected override bool CanDrag { get { return true; } }
        protected override void StorePosition(double x, double y) { overlay.HubMoved(x, y); }
        protected override void OnPress() { overlay.HubPressed(); }
        protected override void OnRelease(bool inside, bool moved) { if (inside && !moved) overlay.HubTapped(); }

        protected override void Draw(Graphics g, int size)
        {
            Theme t = overlay.Theme;
            Color fill = IsPressed ? t.Pressed : t.HubFill;
            if (fill.A < 8) fill = Color.FromArgb(8, fill);
            DrawDisc(g, size, Px(t.RingWidth), fill, t.HubRing, overlay.EditMode);
            float inset = size * 0.16f;
            Layered.FitText(g, t.HubLabel, t.FontName, t.HubText, new RectangleF(inset, inset, size - 2 * inset, size - 2 * inset), size * 0.3f, Px(7));
            if (!overlay.ControlsEnabled)
            {
                float a = size * 0.2f, b = size * 0.8f;
                using (Pen p = new Pen(t.HubText, Math.Max(2f, Px(t.RingWidth + 1)))) g.DrawLine(p, a, b, b, a);
            }
        }
    }

    // Short status message beside the hub. Click-through and never focused.
    internal sealed class Toast : Form
    {
        private readonly Timer timer = new Timer();

        internal Toast()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            Size = new Size(4, 4);
            timer.Interval = 3500;
            timer.Tick += delegate { timer.Stop(); Hide(); };
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= Layered.ExStyle | 0x20; return p; } // + TRANSPARENT
        }

        internal void Say(string text, Rectangle anchor, float dpi, Theme t)
        {
            using (Font font = new Font("Segoe UI", 15f * dpi, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                Size ts;
                using (Bitmap probe = new Bitmap(1, 1))
                using (Graphics g = Graphics.FromImage(probe)) ts = Size.Ceiling(g.MeasureString(text, font, (int)(380 * dpi)));
                int padX = (int)(16 * dpi), padY = (int)(9 * dpi), gap = (int)(10 * dpi);
                Size size = new Size(ts.Width + padX * 2, ts.Height + padY * 2);
                Rectangle area = Screen.FromRectangle(anchor).Bounds;
                int x = anchor.Right + gap;
                if (x + size.Width > area.Right) x = anchor.Left - gap - size.Width;
                int y = Math.Max(area.Top, Math.Min(anchor.Top + anchor.Height / 2 - size.Height / 2, area.Bottom - size.Height));
                x = Math.Max(area.Left, Math.Min(x, area.Right - size.Width));
                using (Bitmap bmp = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                        float w = Math.Max(1f, 1.5f * dpi);
                        using (GraphicsPath path = Layered.Pill(new RectangleF(w, w, size.Width - 2 * w - 1, size.Height - 2 * w - 1)))
                        using (SolidBrush back = new SolidBrush(Color.FromArgb(240, t.Fill.R, t.Fill.G, t.Fill.B)))
                        using (Pen ring = new Pen(UiKit.Opaque(t.Ring), w))
                        {
                            g.FillPath(back, path);
                            g.DrawPath(ring, path);
                        }
                        using (SolidBrush fore = new SolidBrush(UiKit.Opaque(t.Text)))
                            g.DrawString(text, font, fore, new RectangleF(padX, padY, ts.Width + 2, ts.Height + 2));
                    }
                    if (!Visible) { Location = new Point(x, y); Show(); }
                    Layered.Update(this, bmp, new Point(x, y), 1);
                }
            }
            timer.Stop(); timer.Start();
        }

        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }
}
