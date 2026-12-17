using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using VisualMountParking.Markers;

namespace VisualMountParking
{
    /// <summary>
    /// Disegno dell'overlay dei marker sull'immagine della camera: funzioni senza stato,
    /// separate da MainForm.
    /// </summary>
    internal static class OverlayRenderer
    {
        private static void GetStretch(PictureBox pb, out double stretchX, out double stretchY, out int shiftX, out int shiftY)
        {

            if (pb.Image == null || pb.SizeMode == PictureBoxSizeMode.Normal)
            {
                stretchX = 1;
                stretchY = 1;
                shiftX = 0;
                shiftY = 0;
            }
            else
            {
                var rr = GetZoomImageRectangle(pb.ClientRectangle, pb.Image.Size);

                stretchX = (double)rr.Width / pb.Image.Width;
                stretchY = (double)rr.Height / pb.Image.Height;
                shiftX = rr.X;
                shiftY = rr.Y;
            }
        }

        /// <summary>
        /// Rettangolo in cui la PictureBox disegna l'immagine in modalità Zoom: l'immagine viene
        /// scalata per stare tutta nel controllo mantenendo le proporzioni, e centrata. Stesso
        /// calcolo (con gli stessi arrotondamenti) della proprietà interna
        /// PictureBox.ImageRectangle, che prima veniva letta via reflection.
        /// </summary>
        internal static Rectangle GetZoomImageRectangle(Rectangle client, Size image)
        {
            if (image.Width <= 0 || image.Height <= 0)
                return client;
            float ratio = Math.Min((float)client.Width / image.Width, (float)client.Height / image.Height);
            var width = (int)(image.Width * ratio);
            var height = (int)(image.Height * ratio);
            return new Rectangle((client.Width - width) / 2, (client.Height - height) / 2, width, height);
        }

        static readonly Pen penOk1 = new Pen(Color.DarkGreen, 3);
        static readonly Pen penOk2 = new Pen(Color.LightGreen, 1);
        static readonly Pen penRef1 = new Pen(Color.DarkBlue, 3);
        static readonly Pen penRef2 = new Pen(Color.LightBlue, 1);
        static readonly Pen penBad1 = new Pen(Color.DarkRed, 3);
        static readonly Pen penBad2 = new Pen(Color.LightPink, 1);

        static readonly Font drawFont = new Font("Arial", 10);
        static readonly SolidBrush drawBrush = new SolidBrush(Color.Gold);
        static readonly Brush txtBackground = new SolidBrush(Color.FromArgb(100, 0, 0, 0));

        /// <summary>
        /// Disegna sopra l'immagine i marker attesi (croce blu), trovati (croce rossa con lo
        /// spostamento) e coincidenti (croce verde), tenendo conto di come la PictureBox scala
        /// e centra l'immagine.
        /// </summary>
        public static void Draw(PictureBox sender, Graphics g, IEnumerable<ZoneMatch> zoneMatches, bool showingOriginal)
        {
            GetStretch(sender, out var stretchX, out var stretchY, out var shiftX, out var shiftY);

            foreach (var zoneMatch in zoneMatches)
            {
                var sp = zoneMatch.Source;
                var tp = zoneMatch.Target;

                var x = (int)((sp == null ? tp.X : sp.X) * stretchX) + shiftX;
                var y = (int)((sp == null ? tp.Y : sp.Y) * stretchY) + shiftY;

                if (sp != null && tp != null && sp.X == tp.X && sp.Y == tp.Y)
                {
                    // Green cross
                    DrawMarker(g, penOk1, x, y);
                    DrawMarker(g, penOk2, x, y);
                    if (showingOriginal)
                    {
                        var msg = $"id={tp.Id}";
                        DrawStringWithBackground(g, x, y, msg);
                    }
                }
                else
                {
                    if (sp != null)
                    {
                        if (showingOriginal || tp != null)
                        {
                            // Blue cross
                            DrawMarker(g, penRef1, x, y);
                            DrawMarker(g, penRef2, x, y);

                            if (showingOriginal)
                            {
                                var msg = $"id={sp.Id}";
                                DrawStringWithBackground(g, x, y, msg);
                            }
                        }
                    }
                    if (tp != null)
                    {
                        // Red Cross
                        var x1 = (int)(tp.X * stretchX) + shiftX;
                        var y1 = (int)(tp.Y * stretchY) + shiftY;

                        DrawMarker2(g, penBad1, x1, y1);
                        DrawMarker2(g, penBad2, x1, y1);
                        if (sp != null)
                        {
                            if (!showingOriginal)
                            {
                                var msg = $"{tp.X - sp.X},{tp.Y - sp.Y}";
                                DrawStringWithBackground(g, x1, y1, msg);
                            }
                        }
                        g.DrawLine(penBad2, x1, y1, x, y);
                    }
                }
            }
        }

        private static void DrawMarker(Graphics g, Pen pen, int x, int y)
        {
            var delta = 5;
            g.DrawLine(pen, x - delta, y, x + delta, y);
            g.DrawLine(pen, x, y - delta, x, y + delta);
        }
        private static void DrawMarker2(Graphics g, Pen pen, int x, int y)
        {
            var delta = 4;
            g.DrawLine(pen, x - delta, y - delta, x + delta, y + delta);
            g.DrawLine(pen, x + delta, y - delta, x - delta, y + delta);
        }


        private static void DrawStringWithBackground(Graphics g, int x, int y, string msg)
        {
            var txtSize = g.MeasureString(msg, drawFont);
            var txtX = x + 6;
            var txtY = y + 6;
            g.FillRectangle(txtBackground, txtX, txtY, txtSize.Width, txtSize.Height);
            g.DrawString(msg, drawFont, drawBrush, txtX, txtY);
        }
    }
}
