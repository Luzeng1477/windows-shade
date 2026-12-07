using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace WindowShade
{
    internal sealed class RegionEditor : Forms.Form
    {
        private readonly Rectangle _targetBounds;
        internal Rectangle Chosen;
        internal bool Accepted;
        internal RegionEditor(Rectangle targetBounds, Rectangle initial)
        {
            _targetBounds = targetBounds;
            Text = "拖动或缩放蓝框 · 按 Enter 保存 · Esc 取消";
            StartPosition = Forms.FormStartPosition.Manual;
            FormBorderStyle = Forms.FormBorderStyle.SizableToolWindow;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(95, 125, 255);
            Opacity = .52;
            TopMost = true;
            MinimumSize = new Size(WindowGeometry.MinimumEditorWidth, WindowGeometry.MinimumEditorHeight);
            Bounds = initial;
            KeyPreview = true;
        }

        protected override void OnKeyDown(Forms.KeyEventArgs e)
        {
            if (e.KeyCode == Forms.Keys.Enter)
            {
                Chosen = Rectangle.Intersect(Bounds, _targetBounds);
                Accepted = true;
                Close();
            }
            else if (e.KeyCode == Forms.Keys.Escape)
            {
                Accepted = false;
                Close();
            }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosing(Forms.FormClosingEventArgs e)
        {
            if (!Accepted)
            {
                /* Closing the editor without Enter cancels. */
            }
            base.OnFormClosing(e);
        }
    }
}
