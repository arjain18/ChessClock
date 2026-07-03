using System.Globalization;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace ChessClock;

public partial class MainWindow : Window
{
    private static readonly TimeSpan WarningThreshold = TimeSpan.FromSeconds(30);
    private readonly DispatcherTimer _timer;

    private TimeSpan _initialTime = TimeSpan.FromMinutes(5);
    private TimeSpan _playerATime;
    private TimeSpan _playerBTime;
    private DateTimeOffset _lastTick;
    private Player _activePlayer = Player.A;
    private Player? _expiredPlayer;
    private bool _hasActivePlayer;
    private bool _isRunning;

    public MainWindow()
    {
        InitializeComponent();

        _playerATime = _initialTime;
        _playerBTime = _initialTime;

        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };
        _timer.Tick += Timer_Tick;

        UpdateDisplay();
    }

    private enum Player
    {
        A,
        B
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        ProcessElapsedTime();
        UpdateDisplay();
    }

    private void StartPauseButton_Click(object sender, RoutedEventArgs e)
    {
        TogglePause();
    }

    private void SwitchButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchTurn();
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        ResetTimers();
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyInitialTime();
    }

    private void PlayerPanel_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender == PlayerABorder)
        {
            SetActivePlayer(Player.A);
        }
        else if (sender == PlayerBBorder)
        {
            SetActivePlayer(Player.B);
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (InitialMinutesTextBox.IsKeyboardFocusWithin)
        {
            if (e.Key == Key.Enter)
            {
                ApplyInitialTime();
                e.Handled = true;
            }

            return;
        }

        switch (e.Key)
        {
            case Key.Space:
                SwitchTurn();
                e.Handled = true;
                break;
            case Key.P:
                TogglePause();
                e.Handled = true;
                break;
            case Key.R:
                ResetTimers();
                e.Handled = true;
                break;
            case Key.S:
                StartClock();
                e.Handled = true;
                break;
        }
    }

    private void InitialMinutesTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void TogglePause()
    {
        if (_isRunning)
        {
            PauseClock();
        }
        else
        {
            StartClock();
        }
    }

    private void StartClock()
    {
        if (_expiredPlayer is not null)
        {
            return;
        }

        _hasActivePlayer = true;
        _lastTick = DateTimeOffset.Now;
        _isRunning = true;
        _timer.Start();
        UpdateDisplay();
    }

    private void PauseClock()
    {
        if (!_isRunning)
        {
            return;
        }

        ProcessElapsedTime();
        _timer.Stop();
        _isRunning = false;
        UpdateDisplay();
    }

    private void SwitchTurn()
    {
        if (_expiredPlayer is not null)
        {
            return;
        }

        if (_isRunning)
        {
            ProcessElapsedTime();
        }

        if (!_hasActivePlayer)
        {
            _hasActivePlayer = true;
            _activePlayer = Player.A;
        }
        else
        {
            _activePlayer = _activePlayer == Player.A ? Player.B : Player.A;
        }

        _lastTick = DateTimeOffset.Now;
        UpdateDisplay();
    }

    private void SetActivePlayer(Player player)
    {
        if (_expiredPlayer is not null)
        {
            return;
        }

        if (_isRunning)
        {
            ProcessElapsedTime();
        }

        _activePlayer = player;
        _hasActivePlayer = true;
        _lastTick = DateTimeOffset.Now;
        UpdateDisplay();
    }

    private void ResetTimers()
    {
        _timer.Stop();
        _playerATime = _initialTime;
        _playerBTime = _initialTime;
        _activePlayer = Player.A;
        _expiredPlayer = null;
        _hasActivePlayer = false;
        _isRunning = false;
        UpdateDisplay();
    }

    private void ApplyInitialTime()
    {
        if (!int.TryParse(InitialMinutesTextBox.Text, NumberStyles.None, CultureInfo.CurrentCulture, out int minutes) ||
            minutes < 1 ||
            minutes > 999)
        {
            MessageBox.Show(this, "Enter a whole number of minutes from 1 to 999.", "Invalid time", MessageBoxButton.OK, MessageBoxImage.Warning);
            InitialMinutesTextBox.SelectAll();
            InitialMinutesTextBox.Focus();
            return;
        }

        _initialTime = TimeSpan.FromMinutes(minutes);
        ResetTimers();
    }

    private void ProcessElapsedTime()
    {
        if (!_isRunning || !_hasActivePlayer)
        {
            return;
        }

        DateTimeOffset now = DateTimeOffset.Now;
        TimeSpan elapsed = now - _lastTick;
        if (elapsed <= TimeSpan.Zero)
        {
            return;
        }

        _lastTick = now;
        TimeSpan remaining = GetRemainingTime(_activePlayer) - elapsed;
        if (remaining <= TimeSpan.Zero)
        {
            SetRemainingTime(_activePlayer, TimeSpan.Zero);
            _expiredPlayer = _activePlayer;
            _isRunning = false;
            _timer.Stop();
            SystemSounds.Exclamation.Play();
            return;
        }

        SetRemainingTime(_activePlayer, remaining);
    }

    private TimeSpan GetRemainingTime(Player player)
    {
        return player == Player.A ? _playerATime : _playerBTime;
    }

    private void SetRemainingTime(Player player, TimeSpan value)
    {
        if (player == Player.A)
        {
            _playerATime = value;
        }
        else
        {
            _playerBTime = value;
        }
    }

    private void UpdateDisplay()
    {
        PlayerATimerText.Text = FormatTime(_playerATime);
        PlayerBTimerText.Text = FormatTime(_playerBTime);
        PlayerATimerText.Foreground = GetTimerBrush(_playerATime);
        PlayerBTimerText.Foreground = GetTimerBrush(_playerBTime);

        ApplyPlayerStyle(PlayerABorder, Player.A);
        ApplyPlayerStyle(PlayerBBorder, Player.B);

        if (_expiredPlayer is Player expired)
        {
            ClockStateText.Text = $"Player {expired} time expired";
            StartPauseButton.Content = "Expired";
            PlayerAStatusText.Text = expired == Player.A ? "Time expired" : "Stopped";
            PlayerBStatusText.Text = expired == Player.B ? "Time expired" : "Stopped";
            return;
        }

        StartPauseButton.Content = _isRunning ? "Pause" : _hasActivePlayer ? "Resume" : "Start";
        ClockStateText.Text = _isRunning ? $"Player {_activePlayer} to move" : _hasActivePlayer ? "Paused" : "Ready";
        PlayerAStatusText.Text = GetStatusText(Player.A);
        PlayerBStatusText.Text = GetStatusText(Player.B);
    }

    private string GetStatusText(Player player)
    {
        if (!_hasActivePlayer)
        {
            return "Waiting";
        }

        if (_activePlayer != player)
        {
            return "Waiting";
        }

        return _isRunning ? "Running" : "Paused";
    }

    private void ApplyPlayerStyle(Border border, Player player)
    {
        if (_expiredPlayer == player)
        {
            border.Background = (Brush)FindResource("ExpiredPanelBrush");
            border.BorderBrush = (Brush)FindResource("WarningTimerBrush");
            return;
        }

        if (_hasActivePlayer && _activePlayer == player)
        {
            border.Background = (Brush)FindResource("ActivePanelBrush");
            border.BorderBrush = (Brush)FindResource("ActiveBorderBrush");
            return;
        }

        border.Background = (Brush)FindResource("PanelBrush");
        border.BorderBrush = (Brush)FindResource("BorderBrush");
    }

    private Brush GetTimerBrush(TimeSpan remaining)
    {
        return remaining <= WarningThreshold ? (Brush)FindResource("WarningTimerBrush") : (Brush)FindResource("NormalTimerBrush");
    }

    private static string FormatTime(TimeSpan remaining)
    {
        int totalSeconds = Math.Max(0, (int)Math.Ceiling(remaining.TotalSeconds));
        int hours = totalSeconds / 3600;
        int minutes = totalSeconds / 60 % 60;
        int seconds = totalSeconds % 60;

        return hours > 0 ? $"{hours}:{minutes:00}:{seconds:00}" : $"{minutes:00}:{seconds:00}";
    }
}
