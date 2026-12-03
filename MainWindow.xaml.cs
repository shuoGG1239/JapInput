using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using JapInput.Core;

namespace JapInput;

/// <summary>提示列表中的一条候选.</summary>
public sealed record KanaHint(string Text, KanaType Type);

public partial class MainWindow : Window
{
    private KanaType _kanaType = KanaType.Hiragana;
    private bool _alwaysOnTop = true;

    /// <summary>程序自己改写输入框时置位, 避免 TextChanged 递归处理.</summary>
    private bool _suppressTextChanged;

    public MainWindow()
    {
        InitializeComponent();
        UpdateTypeButton();
        Topmost = _alwaysOnTop;
        UpdatePinButton();
        UpdatePlaceholder();
        Loaded += (_, _) => InputBox.Focus();
    }

    // ---------------- 窗口外壳: 拖动 / 置顶 / 最小化 / 关闭 ----------------

    private void OnWindowMouseDown(object sender, MouseButtonEventArgs e)
    {
        // 只在空白区域拖动窗口, 输入框选词、列表点击等交给控件自己处理
        if (e.OriginalSource is DependencyObject source && IsInteractive(source))
        {
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
            InputBox.Focus();
        }
    }

    private static bool IsInteractive(DependencyObject source)
    {
        for (DependencyObject? node = source; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is TextBox or ListBox or Button)
            {
                return true;
            }
        }

        return false;
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnTogglePinClick(object sender, RoutedEventArgs e)
    {
        _alwaysOnTop = !_alwaysOnTop;
        Topmost = _alwaysOnTop;
        UpdatePinButton();
    }

    private void UpdatePinButton()
    {
        BtnPin.Content = _alwaysOnTop ? "⊙" : "○";
        BtnPin.ToolTip = _alwaysOnTop ? "窗口置顶: 开 (点击关闭)" : "窗口置顶: 关 (点击开启)";
        BtnPin.Opacity = _alwaysOnTop ? 1.0 : 0.4;
    }

    // ---------------- 输入 ----------------

    private void OnInputTextChanged(object sender, TextChangedEventArgs e)
    {
        UpdatePlaceholder();

        if (_suppressTextChanged)
        {
            return;
        }

        // 尾部罗马音能完整匹配时立即替换为当前类型的假名
        var kana = KanaConverter.ReplaceTrailingRomaji(InputBox.Text);
        if (kana is not null && kana != InputBox.Text)
        {
            SetInputText(KanaConverter.ChangeKanaType(kana, _kanaType));
        }

        RefreshHints();
    }

    private void SetInputText(string text)
    {
        _suppressTextChanged = true;
        try
        {
            InputBox.Text = text;
            InputBox.CaretIndex = text.Length;
            UpdatePlaceholder();
        }
        finally
        {
            _suppressTextChanged = false;
        }
    }

    private void UpdatePlaceholder() =>
        Placeholder.Visibility = InputBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

    private void OnInputPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down when IsHintListOpen:
                // 下键: 进入候选列表并从第一项开始选
                HintList.Focus();
                HintList.SelectedIndex = 0;
                e.Handled = true;
                break;

            case Key.Escape when IsHintListOpen:
                HideHints();
                e.Handled = true;
                break;
        }
    }

    // ---------------- 候选列表 ----------------

    private bool IsHintListOpen => HintList.Visibility == Visibility.Visible && HintList.Items.Count > 0;

    private void RefreshHints()
    {
        var hints = KanaConverter.GetHints(InputBox.Text);
        if (hints is null)
        {
            HideHints();
            return;
        }

        HintList.Items.Clear();
        HintList.Items.Add(new KanaHint(hints.Value.Katakana, KanaType.Katakana));
        HintList.Items.Add(new KanaHint(hints.Value.Hiragana, KanaType.Hiragana));
        HintList.SelectedIndex = -1;
        HintList.Visibility = Visibility.Visible;
    }

    private void HideHints()
    {
        HintList.Items.Clear();
        HintList.Visibility = Visibility.Collapsed;
    }

    private void OnHintClicked(object sender, MouseButtonEventArgs e)
    {
        // 只有真正点在条目上才采纳, 点空白处不响应
        if (e.OriginalSource is not DependencyObject source)
        {
            return;
        }

        if (FindAncestor<ListBoxItem>(source)?.DataContext is KanaHint hint)
        {
            ApplyHint(hint);
        }
    }

    private void OnHintPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when HintList.SelectedItem is KanaHint hint:
                ApplyHint(hint);
                e.Handled = true;
                break;

            case Key.Up when HintList.SelectedIndex <= 0:
                // 首项再按上键: 回到输入框
                ReturnToInput();
                e.Handled = true;
                break;

            case Key.Escape:
                HideHints();
                InputBox.Focus();
                e.Handled = true;
                break;
        }
    }

    private void OnHintLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        // 焦点离开列表时清掉选中态, 避免高亮"卡住"
        if (!HintList.IsKeyboardFocusWithin)
        {
            HintList.SelectedIndex = -1;
        }
    }

    private void ApplyHint(KanaHint hint)
    {
        // 与原实现一致: 采纳后收起列表, 不再重复弹出一份相同提示
        SetInputText(hint.Text);
        HideHints();

        // 采纳哪种假名, 输出模式就跟随哪种
        if (hint.Type != _kanaType)
        {
            _kanaType = hint.Type;
            UpdateTypeButton();
        }

        ReturnToInput();
    }

    private void ReturnToInput()
    {
        InputBox.Focus();
        InputBox.CaretIndex = InputBox.Text.Length;
        HintList.SelectedIndex = -1;
    }

    private static T? FindAncestor<T>(DependencyObject? node) where T : DependencyObject
    {
        while (node is not null)
        {
            if (node is T match)
            {
                return match;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return null;
    }

    // ---------------- 平假名 / 片假名切换 ----------------

    private void OnToggleTypeClick(object sender, RoutedEventArgs e) =>
        SwitchKanaType(_kanaType == KanaType.Hiragana ? KanaType.Katakana : KanaType.Hiragana);

    private void SwitchKanaType(KanaType type)
    {
        if (type == _kanaType)
        {
            return;
        }

        _kanaType = type;
        UpdateTypeButton();
        SetInputText(KanaConverter.ChangeKanaType(InputBox.Text, type));
    }

    private void UpdateTypeButton()
    {
        // 按钮显示"可切换到"的那一种假名
        BtnType.Content = _kanaType == KanaType.Hiragana ? "ア" : "あ";
        BtnType.ToolTip = _kanaType == KanaType.Hiragana
            ? "当前输出: 平假名, 点击切换为片假名"
            : "当前输出: 片假名, 点击切换为平假名";
    }
}
