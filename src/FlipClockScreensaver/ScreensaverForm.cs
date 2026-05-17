using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace FlipClockScreensaver;

internal sealed class ScreensaverForm : Form
{
    private const string ImageDirectory = @"C:\images";
    private static readonly TimeSpan DisplaySegmentDuration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan FlipDuration = TimeSpan.FromMilliseconds(750);
    private static readonly HashSet<string> SupportedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".bmp",
        ".gif",
        ".webp"
    };

    private readonly bool _isPreview;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly DateTime _startedAt = DateTime.Now;

    private DisplayMode _displayMode = DisplayMode.Clock;
    private long _displaySegmentIndex;
    private DateTime _displayedMinute;
    private DateTime _flipStartedAt;
    private string _currentTime;
    private string _previousTime;
    private Image? _currentImage;
    private Point? _mouseBaseline;
    private bool _cursorHidden;

    public ScreensaverForm(Rectangle bounds, bool isPreview)
    {
        _isPreview = isPreview;

        var now = DateTime.Now;
        _displayedMinute = TruncateToMinute(now);
        _currentTime = now.ToString("HH:mm");
        _previousTime = _currentTime;
        _flipStartedAt = now - FlipDuration;

        Bounds = bounds;
        BackColor = Color.Black;
        Cursor = Cursors.Default;
        DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.None;
        KeyPreview = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = !isPreview;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);

        _timer = new System.Windows.Forms.Timer
        {
            Interval = 250
        };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    public event EventHandler? ExitRequested;

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        if (!_isPreview && !_cursorHidden)
        {
            Cursor.Hide();
            _cursorHidden = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.Clear(Color.Black);
        e.Graphics.CompositingQuality = CompositingQuality.HighQuality;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        if (_displayMode == DisplayMode.Image)
        {
            DrawImage(e.Graphics);
        }
        else
        {
            DrawClock(e.Graphics);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_isPreview)
        {
            return;
        }

        var currentLocation = PointToScreen(e.Location);
        if (_mouseBaseline is null)
        {
            _mouseBaseline = currentLocation;
            return;
        }

        var distance = Math.Abs(currentLocation.X - _mouseBaseline.Value.X) +
            Math.Abs(currentLocation.Y - _mouseBaseline.Value.Y);

        if (distance > 8)
        {
            RequestExit();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        RequestExit();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        RequestExit();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        _currentImage?.Dispose();
        _currentImage = null;

        if (_cursorHidden)
        {
            Cursor.Show();
            _cursorHidden = false;
        }

        base.OnFormClosed(e);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        var elapsed = now - _startedAt;
        var segmentIndex = (long)(elapsed.TotalMilliseconds / DisplaySegmentDuration.TotalMilliseconds);

        if (segmentIndex != _displaySegmentIndex)
        {
            _displaySegmentIndex = segmentIndex;
            _displayMode = segmentIndex % 2 == 0 ? DisplayMode.Clock : DisplayMode.Image;

            if (_displayMode == DisplayMode.Image)
            {
                LoadRandomImage();
            }
            else
            {
                ClearCurrentImage();
            }

            Invalidate();
        }

        var currentMinute = TruncateToMinute(now);
        if (currentMinute != _displayedMinute)
        {
            _displayedMinute = currentMinute;
            _previousTime = _currentTime;
            _currentTime = now.ToString("HH:mm");
            _flipStartedAt = now;
            Invalidate();
        }
        else if (now - _flipStartedAt < FlipDuration)
        {
            Invalidate();
        }
    }

    private void DrawClock(Graphics graphics)
    {
        var client = ClientRectangle;
        if (client.Width <= 0 || client.Height <= 0)
        {
            return;
        }

        var cardHeight = Math.Min(client.Height * 0.58f, client.Width * 0.24f);
        var cardWidth = cardHeight * 0.68f;
        var gap = Math.Max(6f, cardWidth * 0.08f);
        var colonWidth = cardWidth * 0.24f;
        var totalWidth = cardWidth * 4f + colonWidth + gap * 4f;

        if (totalWidth > client.Width * 0.92f)
        {
            var scale = (client.Width * 0.92f) / totalWidth;
            cardWidth *= scale;
            cardHeight *= scale;
            gap *= scale;
            colonWidth *= scale;
            totalWidth = cardWidth * 4f + colonWidth + gap * 4f;
        }

        var startX = client.Left + (client.Width - totalWidth) / 2f;
        var startY = client.Top + (client.Height - cardHeight) / 2f;
        var fontSize = Math.Max(16f, cardHeight * 0.58f);

        using var digitFont = new Font("Segoe UI Semibold", fontSize, FontStyle.Regular, GraphicsUnit.Pixel);
        using var colonFont = new Font("Segoe UI Semibold", fontSize * 0.88f, FontStyle.Regular, GraphicsUnit.Pixel);

        var flipProgress = Math.Clamp((DateTime.Now - _flipStartedAt).TotalMilliseconds / FlipDuration.TotalMilliseconds, 0d, 1d);
        var x = startX;

        for (var i = 0; i < _currentTime.Length; i++)
        {
            var currentCharacter = _currentTime[i];
            var previousCharacter = i < _previousTime.Length ? _previousTime[i] : currentCharacter;

            if (currentCharacter == ':')
            {
                DrawColon(graphics, new RectangleF(x, startY, colonWidth, cardHeight), colonFont);
                x += colonWidth + gap;
                continue;
            }

            var cardBounds = new RectangleF(x, startY, cardWidth, cardHeight);
            DrawDigitCard(
                graphics,
                cardBounds,
                digitFont,
                currentCharacter,
                previousCharacter,
                currentCharacter != previousCharacter,
                flipProgress);

            x += cardWidth + gap;
        }
    }

    private static void DrawDigitCard(
        Graphics graphics,
        RectangleF bounds,
        Font font,
        char currentCharacter,
        char previousCharacter,
        bool isFlipping,
        double flipProgress)
    {
        if (!isFlipping || flipProgress >= 1d)
        {
            DrawCardFace(graphics, bounds, font, currentCharacter, CardShade.Normal);
            return;
        }

        if (flipProgress < 0.5d)
        {
            DrawCardFace(graphics, bounds, font, previousCharacter, CardShade.Normal);
            var foldAmount = 1d - flipProgress * 2d;
            DrawFlipOverlay(graphics, bounds, font, previousCharacter, topHalf: true, foldAmount, CardShade.FoldingOut);
            return;
        }

        DrawCardFace(graphics, bounds, font, currentCharacter, CardShade.Normal);
        var revealAmount = (flipProgress - 0.5d) * 2d;
        DrawFlipOverlay(graphics, bounds, font, currentCharacter, topHalf: false, revealAmount, CardShade.FoldingIn);
    }

    private static void DrawCardFace(Graphics graphics, RectangleF bounds, Font font, char character, CardShade shade)
    {
        var radius = Math.Max(8f, bounds.Width * 0.09f);
        using var path = CreateRoundedRectangle(bounds, radius);
        using var fill = new LinearGradientBrush(
            bounds,
            shade switch
            {
                CardShade.FoldingOut => Color.FromArgb(44, 44, 44),
                CardShade.FoldingIn => Color.FromArgb(58, 58, 58),
                _ => Color.FromArgb(28, 28, 28)
            },
            shade switch
            {
                CardShade.FoldingOut => Color.FromArgb(18, 18, 18),
                CardShade.FoldingIn => Color.FromArgb(38, 38, 38),
                _ => Color.FromArgb(12, 12, 12)
            },
            LinearGradientMode.Vertical);
        using var border = new Pen(Color.FromArgb(82, 82, 82), Math.Max(1f, bounds.Width * 0.012f));
        using var splitPen = new Pen(Color.FromArgb(0, 0, 0), Math.Max(1f, bounds.Height * 0.012f));
        using var textBrush = new SolidBrush(Color.FromArgb(242, 242, 242));
        using var shadowBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
        using var textFormat = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap
        };

        graphics.FillPath(fill, path);
        graphics.DrawPath(border, path);

        var splitY = bounds.Top + bounds.Height / 2f;
        graphics.DrawLine(splitPen, bounds.Left + radius * 0.35f, splitY, bounds.Right - radius * 0.35f, splitY);

        var textBounds = bounds;
        textBounds.Offset(bounds.Width * 0.018f, bounds.Height * 0.025f);
        graphics.DrawString(character.ToString(), font, shadowBrush, textBounds, textFormat);

        textBounds = bounds;
        graphics.DrawString(character.ToString(), font, textBrush, textBounds, textFormat);
    }

    private static void DrawFlipOverlay(
        Graphics graphics,
        RectangleF bounds,
        Font font,
        char character,
        bool topHalf,
        double amount,
        CardShade shade)
    {
        var halfHeight = bounds.Height / 2f;
        var visibleHeight = Math.Max(2f, (float)(halfHeight * amount));
        var overlayBounds = topHalf
            ? new RectangleF(bounds.Left, bounds.Top + halfHeight - visibleHeight, bounds.Width, visibleHeight)
            : new RectangleF(bounds.Left, bounds.Top + halfHeight, bounds.Width, visibleHeight);

        var previousClip = graphics.Clip;
        graphics.SetClip(overlayBounds);
        DrawCardFace(graphics, bounds, font, character, shade);
        graphics.Clip = previousClip;
    }

    private static void DrawColon(Graphics graphics, RectangleF bounds, Font font)
    {
        using var brush = new SolidBrush(Color.FromArgb(232, 232, 232));
        using var shadowBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        var shadowBounds = bounds;
        shadowBounds.Offset(bounds.Width * 0.06f, bounds.Height * 0.02f);
        graphics.DrawString(":", font, shadowBrush, shadowBounds, format);
        graphics.DrawString(":", font, brush, bounds, format);
    }

    private void DrawImage(Graphics graphics)
    {
        if (_currentImage is null)
        {
            DrawNoImagesMessage(graphics);
            return;
        }

        var client = ClientRectangle;
        var imageRatio = Math.Min(
            client.Width / (float)_currentImage.Width,
            client.Height / (float)_currentImage.Height);
        var width = _currentImage.Width * imageRatio;
        var height = _currentImage.Height * imageRatio;
        var destination = new RectangleF(
            client.Left + (client.Width - width) / 2f,
            client.Top + (client.Height - height) / 2f,
            width,
            height);

        using var attributes = new ImageAttributes();
        attributes.SetWrapMode(WrapMode.TileFlipXY);

        graphics.DrawImage(
            _currentImage,
            Rectangle.Round(destination),
            0,
            0,
            _currentImage.Width,
            _currentImage.Height,
            GraphicsUnit.Pixel,
            attributes);
    }

    private void DrawNoImagesMessage(Graphics graphics)
    {
        var client = ClientRectangle;
        var fontSize = Math.Max(14f, Math.Min(client.Width, client.Height) * 0.045f);

        using var titleFont = new Font("Segoe UI Semibold", fontSize, FontStyle.Regular, GraphicsUnit.Pixel);
        using var bodyFont = new Font("Segoe UI", fontSize * 0.48f, FontStyle.Regular, GraphicsUnit.Pixel);
        using var titleBrush = new SolidBrush(Color.FromArgb(238, 238, 238));
        using var bodyBrush = new SolidBrush(Color.FromArgb(178, 178, 178));
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        var centerY = client.Top + client.Height / 2f;
        graphics.DrawString("No images found", titleFont, titleBrush, new RectangleF(client.Left, centerY - fontSize, client.Width, fontSize * 1.2f), format);
        graphics.DrawString(@"Add pictures to C:\images", bodyFont, bodyBrush, new RectangleF(client.Left, centerY + fontSize * 0.4f, client.Width, fontSize), format);
    }

    private void LoadRandomImage()
    {
        ClearCurrentImage();

        List<string> files;
        try
        {
            if (!Directory.Exists(ImageDirectory))
            {
                return;
            }

            files = Directory
                .EnumerateFiles(ImageDirectory)
                .Where(file => SupportedImageExtensions.Contains(Path.GetExtension(file)))
                .ToList();
        }
        catch
        {
            return;
        }

        while (files.Count > 0)
        {
            var index = Random.Shared.Next(files.Count);
            var path = files[index];
            files.RemoveAt(index);

            try
            {
                using var stream = new MemoryStream(File.ReadAllBytes(path));
                using var image = Image.FromStream(stream);
                _currentImage = new Bitmap(image);
                return;
            }
            catch
            {
                // Try another file if an image is unreadable or in use.
            }
        }
    }

    private void ClearCurrentImage()
    {
        _currentImage?.Dispose();
        _currentImage = null;
    }

    private void RequestExit()
    {
        if (!_isPreview)
        {
            ExitRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private static DateTime TruncateToMinute(DateTime value)
    {
        return new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);
    }

    private static GraphicsPath CreateRoundedRectangle(RectangleF rectangle, float radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2f;
        var arc = new RectangleF(rectangle.Location, new SizeF(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = rectangle.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = rectangle.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = rectangle.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();

        return path;
    }

    private enum CardShade
    {
        Normal,
        FoldingOut,
        FoldingIn
    }
}
