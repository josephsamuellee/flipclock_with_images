using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;

namespace FlipClockScreensaver;

public partial class FlipDigit : UserControl
{
    public static readonly DependencyProperty DigitProperty = DependencyProperty.Register(
        nameof(Digit),
        typeof(char),
        typeof(FlipDigit),
        new PropertyMetadata('0', OnDigitPropertyChanged));

    public static readonly DependencyProperty AnimateChangesProperty = DependencyProperty.Register(
        nameof(AnimateChanges),
        typeof(bool),
        typeof(FlipDigit),
        new PropertyMetadata(false));

    private char _displayed = '0';
    private bool _animating;

    public FlipDigit()
    {
        InitializeComponent();
        _displayed = Digit;
        DigitText.Text = Digit.ToString();
    }

    public char Digit
    {
        get => (char)GetValue(DigitProperty);
        set => SetValue(DigitProperty, value);
    }

    public bool AnimateChanges
    {
        get => (bool)GetValue(AnimateChangesProperty);
        set => SetValue(AnimateChangesProperty, value);
    }

    private static void OnDigitPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FlipDigit control) return;
        var next = (char)e.NewValue;
        if (next < '0' || next > '9') next = '0';
        control.ApplyDigit(next);
    }

    private void ApplyDigit(char next)
    {
        if (next == _displayed) return;

        if (!AnimateChanges || _animating)
        {
            _displayed = next;
            DigitText.Text = next.ToString();
            Projection.BeginAnimation(PlaneProjection.RotationXProperty, null);
            Projection.RotationX = 0;
            return;
        }

        _animating = true;

        var animDown = new DoubleAnimation(0, -90, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };

        DoubleAnimation? animUp = null;

        animDown.Completed += OnDownCompleted;
        Projection.BeginAnimation(PlaneProjection.RotationXProperty, animDown);

        void OnDownCompleted(object? sender, EventArgs args)
        {
            animDown.Completed -= OnDownCompleted;
            Projection.BeginAnimation(PlaneProjection.RotationXProperty, null);
            Projection.RotationX = 90;
            DigitText.Text = next.ToString();

            animUp = new DoubleAnimation(90, 0, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            animUp.Completed += OnUpCompleted;
            Projection.BeginAnimation(PlaneProjection.RotationXProperty, animUp);
        }

        void OnUpCompleted(object? sender, EventArgs args)
        {
            if (animUp != null) animUp.Completed -= OnUpCompleted;
            Projection.BeginAnimation(PlaneProjection.RotationXProperty, null);
            Projection.RotationX = 0;
            _displayed = next;
            _animating = false;
        }
    }
}
