#nullable enable
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SplitWireTurkey
{
    /// <summary>
    /// Pencereyi bulunduğu monitörün çalışma alanına (görev çubuğu hariç) sığdırır ve sekme
    /// içeriklerini kaydırılabilir yapar.
    ///
    /// Sekmeler pencere yüksekliğini sabit değerlerle (ör. Gelişmiş 920) ayarlıyor. Ölçeği %125
    /// olan 1920x1080 bir laptopta kullanılabilir yükseklik yalnızca ~816 birim; pencere görev
    /// çubuğunun altına taşıyor ve alttaki butonlar ekran dışında kalıyordu. Artık:
    ///  - pencere yüksekliği en fazla çalışma alanı kadar olur, alt kenar görev çubuğunu geçmez
    ///    (sekme değişiminde, açılışta, pencere sürüklenip bırakıldığında, ölçek / çözünürlük /
    ///    görev çubuğu değiştiğinde);
    ///  - sığmayan sekme içeriği kendi içinde, yumuşak tekerlek kaydırmasıyla kayar; sekme
    ///    başlıkları ve köşedeki yardım butonu sabit kalır.
    /// Ekran yeterince büyükse hiçbir şey değişmez.
    /// </summary>
    public partial class MainWindow
    {
        private const double DefaultMinHeight = 640;
        private double _requestedWindowHeight = double.NaN;
        private bool _windowFitHooked;

        /// <summary>Her sekmenin içeriğini dikey kaydırılabilir bir ScrollViewer'a sarar (constructor'dan çağrılır).</summary>
        private void WrapTabContentsInScrollViewers()
        {
            foreach (var item in TabControl.Items)
            {
                if (item is not TabItem tab || tab.Content is not FrameworkElement content || content is ScrollViewer) continue;
                tab.Content = null;
                var viewer = new ScrollViewer
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    PanningMode = PanningMode.VerticalOnly,
                    Focusable = false,
                    Content = content
                };
                SmoothScroll.Attach(viewer);
                tab.Content = viewer;
            }
        }

        private void HookWindowFit()
        {
            if (_windowFitHooked) return;
            _windowFitHooked = true;
            SourceInitialized += (_, _) =>
            {
                if (PresentationSource.FromVisual(this) is HwndSource source) source.AddHook(WindowFitWndProc);
            };
            Loaded += (_, _) => RefitWindow(TimeSpan.Zero);
        }

        private IntPtr WindowFitWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_EXITSIZEMOVE = 0x0232, WM_DPICHANGED = 0x02E0, WM_DISPLAYCHANGE = 0x007E, WM_SETTINGCHANGE = 0x001A;
            const int SPI_SETWORKAREA = 0x002F;
            switch (msg)
            {
                case WM_EXITSIZEMOVE:
                case WM_DISPLAYCHANGE:
                case WM_DPICHANGED:
                case WM_SETTINGCHANGE when wParam.ToInt32() == SPI_SETWORKAREA:
                    // Sürükleme bittikten / ekran değiştikten sonra, Windows'un kendi işini bitirmesini bekle.
                    Dispatcher.BeginInvoke(new Action(() => RefitWindow(TimeSpan.FromMilliseconds(250))),
                        System.Windows.Threading.DispatcherPriority.Background);
                    break;
            }
            return IntPtr.Zero;
        }

        private void RefitWindow(TimeSpan duration)
        {
            if (WindowState != WindowState.Normal) return;
            var height = double.IsNaN(_requestedWindowHeight) ? Height : _requestedWindowHeight;
            AnimateWindowHeightFitted(height, duration);
        }

        /// <summary>Pencerenin bulunduğu monitörün çalışma alanı, WPF birimleriyle (ölçekten bağımsız).</summary>
        private Rect GetCurrentWorkAreaDip()
        {
            try
            {
                var handle = new WindowInteropHelper(this).Handle;
                var source = PresentationSource.FromVisual(this);
                if (handle != IntPtr.Zero && source?.CompositionTarget != null)
                {
                    var wa = System.Windows.Forms.Screen.FromHandle(handle).WorkingArea;
                    var m = source.CompositionTarget.TransformFromDevice;
                    var topLeft = m.Transform(new Point(wa.Left, wa.Top));
                    var bottomRight = m.Transform(new Point(wa.Right, wa.Bottom));
                    return new Rect(topLeft, bottomRight);
                }
            }
            catch (Exception _ignoredEx) { System.Diagnostics.Debug.WriteLine($"[Ignored] {_ignoredEx.Message}"); }
            return SystemParameters.WorkArea;
        }

        /// <summary>
        /// İstenen yüksekliği çalışma alanına sığdırıp animasyonla uygular; gerekirse pencereyi
        /// yukarı/sola çeker ki alt kenar görev çubuğunu, sağ kenar ekranı geçmesin.
        /// </summary>
        private void AnimateWindowHeightFitted(double requestedHeight, TimeSpan duration)
        {
            _requestedWindowHeight = requestedHeight;

            // Pencere henüz gösterilmediyse (ör. XAML yüklenirken bir ComboBox'ın SelectionChanged'i
            // boyutu güncelliyor) Top/Left tanımsız (NaN) ve animasyon hata fırlatır. Boyutu doğrudan
            // yaz; sığdırma Loaded'da RefitWindow ile yapılır.
            if (!IsLoaded || double.IsNaN(Top) || double.IsNaN(Left))
            {
                BeginAnimation(HeightProperty, null);
                Height = requestedHeight;
                return;
            }

            var work = GetCurrentWorkAreaDip();

            var targetHeight = Math.Min(requestedHeight, work.Height);
            MinHeight = Math.Min(DefaultMinHeight, work.Height);

            var currentTop = Top;
            var targetTop = currentTop;
            if (targetTop + targetHeight > work.Bottom) targetTop = work.Bottom - targetHeight;
            if (targetTop < work.Top) targetTop = work.Top;

            var width = double.IsNaN(Width) ? ActualWidth : Width;
            var targetLeft = Left;
            if (targetLeft + width > work.Right) targetLeft = work.Right - width;
            if (targetLeft < work.Left) targetLeft = work.Left;

            var currentHeight = double.IsNaN(Height) ? ActualHeight : Height;
            BeginAnimation(HeightProperty, null);
            if (duration <= TimeSpan.Zero)
            {
                BeginAnimation(TopProperty, null);
                BeginAnimation(LeftProperty, null);
                Height = targetHeight;
                Top = targetTop;
                Left = targetLeft;
                return;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var heightAnim = new DoubleAnimation { From = currentHeight, To = targetHeight, Duration = duration, EasingFunction = ease, FillBehavior = FillBehavior.Stop };
            BeginAnimation(HeightProperty, heightAnim);
            Height = targetHeight;
            AnimateWindowPosition(TopProperty, currentTop, targetTop, duration, ease);
            AnimateWindowPosition(LeftProperty, Left, targetLeft, duration, ease);
        }

        private void AnimateWindowPosition(DependencyProperty property, double from, double to, TimeSpan duration, IEasingFunction ease)
        {
            if (Math.Abs(from - to) < 0.5) return;
            // FillBehavior.Stop + son değeri hemen yerel özelliğe yazmak: 1 karelik sıçramayı önler
            // ve kullanıcının pencereyi sonradan sürüklemesini bozmaz.
            var animation = new DoubleAnimation { From = from, To = to, Duration = duration, EasingFunction = ease, FillBehavior = FillBehavior.Stop };
            BeginAnimation(property, animation);
            SetValue(property, to);
        }
    }

    /// <summary>Fare tekerleğiyle sıçramadan, yumuşak (ease-out) kaydırma.</summary>
    internal static class SmoothScroll
    {
        private static readonly DependencyProperty TargetOffsetProperty =
            DependencyProperty.RegisterAttached("TargetOffset", typeof(double), typeof(SmoothScroll), new PropertyMetadata(double.NaN));

        private static readonly DependencyProperty AnimatedOffsetProperty =
            DependencyProperty.RegisterAttached("AnimatedOffset", typeof(double), typeof(SmoothScroll),
                new PropertyMetadata(0.0, (d, e) => ((ScrollViewer)d).ScrollToVerticalOffset((double)e.NewValue)));

        private static readonly DependencyProperty IsAnimatingProperty =
            DependencyProperty.RegisterAttached("IsAnimating", typeof(bool), typeof(SmoothScroll), new PropertyMetadata(false));

        public static void Attach(ScrollViewer viewer) => viewer.PreviewMouseWheel += OnPreviewMouseWheel;

        private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var viewer = (ScrollViewer)sender;
            if (viewer.ScrollableHeight <= 0) return;

            // İçteki kendi kaydırma alanı olan bir denetim (liste, çok satırlı metin) önce kendisi kaysın.
            if (e.OriginalSource is DependencyObject source && HasInnerScrollableViewer(source, viewer, e.Delta)) return;

            e.Handled = true;
            // Art arda tekerlek hareketleri hedefi biriktirir; animasyon yokken (ör. çubuk sürüklendiyse)
            // gerçek konumdan başlanır.
            var current = (bool)viewer.GetValue(IsAnimatingProperty) ? (double)viewer.GetValue(TargetOffsetProperty) : viewer.VerticalOffset;
            if (double.IsNaN(current)) current = viewer.VerticalOffset;
            var target = Math.Max(0, Math.Min(viewer.ScrollableHeight, current - e.Delta * 0.6));
            viewer.SetValue(TargetOffsetProperty, target);

            var animation = new DoubleAnimation
            {
                From = viewer.VerticalOffset,
                To = target,
                Duration = TimeSpan.FromMilliseconds(220),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            animation.Completed += (_, _) => viewer.SetValue(IsAnimatingProperty, false);
            viewer.SetValue(IsAnimatingProperty, true);
            viewer.BeginAnimation(AnimatedOffsetProperty, animation);
            // Temel değer animasyon başladıktan SONRA yazılır (önce yazılırsa bir kare hedefe sıçrar);
            // animasyon bitince etkin değer bu temel değere, yani hedefe döner.
            viewer.SetValue(AnimatedOffsetProperty, target);
        }

        private static bool HasInnerScrollableViewer(DependencyObject start, ScrollViewer outer, int delta)
        {
            for (var d = start; d != null && d != outer; d = VisualTreeHelper.GetParent(d) ?? LogicalTreeHelper.GetParent(d))
            {
                if (d is ScrollViewer inner && inner.ScrollableHeight > 0)
                {
                    var canScroll = delta > 0 ? inner.VerticalOffset > 0 : inner.VerticalOffset < inner.ScrollableHeight;
                    if (canScroll) return true;
                }
            }
            return false;
        }
    }
}
