using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using SpeechApp.Models;
using SpeechApp.Services;

namespace SpeechApp;

/// <summary>
/// Metni sesli okuyan (Text-to-Speech) ve mikrofondan alınan konuşmayı metne çeviren
/// (Speech-to-Text) uygulamanın ana penceresi. Aynı anda tek işlem yapılır.
/// </summary>
public class MainForm : Form
{
    private TextToSpeechService? _tts;
    private readonly SpeechToTextService _stt = new();
    private readonly List<RecognitionEntry> _entries = new();
    private AppState _state = AppState.Idle;

    // Durum göstergesi
    private readonly Label _stateLabel = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 12F, FontStyle.Bold),
        ForeColor = Color.White
    };

    private readonly ToolStripStatusLabel _messageLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    // Text-to-Speech bölümü
    private readonly TextBox _ttsText = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Segoe UI", 11F),
        Text = "Merhaba! Bu metin Windows'un yerleşik ses motoruyla okunuyor."
    };

    private readonly ComboBox _voiceBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly TrackBar _rateBar = new() { Minimum = -10, Maximum = 10, Value = 0, TickFrequency = 5, Width = 160 };
    private readonly Label _rateLabel = new() { Text = "Hız: 0", AutoSize = true, Margin = new Padding(3, 8, 3, 3) };
    private readonly Button _speakButton = new() { Text = "Oku (Başlat)", AutoSize = true };
    private readonly Button _pauseButton = new() { Text = "Duraklat", AutoSize = true };
    private readonly Button _stopSpeakButton = new() { Text = "Durdur", AutoSize = true };
    private readonly Button _clearTtsButton = new() { Text = "Temizle", AutoSize = true };

    // Speech-to-Text bölümü
    private readonly ComboBox _recognizerBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 300 };
    private readonly ProgressBar _levelBar = new() { Dock = DockStyle.Fill, Maximum = 100, Height = 14 };

    private readonly RichTextBox _sttText = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 11F)
    };

    private readonly ListBox _historyBox = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
    private readonly Button _listenButton = new() { Text = "Dinlemeyi Başlat", AutoSize = true };
    private readonly Button _stopListenButton = new() { Text = "Durdur", AutoSize = true };
    private readonly Button _clearSttButton = new() { Text = "Temizle", AutoSize = true };
    private readonly Button _saveButton = new() { Text = "TXT'ye Kaydet", AutoSize = true };

    public MainForm()
    {
        Text = "Speech-to-Text / Text-to-Speech Uygulaması";
        ClientSize = new Size(1040, 640);
        MinimumSize = new Size(860, 520);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        WireEvents();
        InitializeSpeech();
        SetState(AppState.Idle);
    }

    // ---------------------------------------------------------------- Arayüz

    private void BuildLayout()
    {
        var statusPanel = new Panel { Dock = DockStyle.Top, Height = 44 };
        statusPanel.Controls.Add(_stateLabel);

        var split = new SplitContainer { Dock = DockStyle.Fill };
        Load += (_, _) => split.SplitterDistance = split.Width / 2; // Boyut belli olduktan sonra ayarlanmalıdır
        split.Panel1.Padding = new Padding(8);
        split.Panel2.Padding = new Padding(8);
        split.Panel1.Controls.Add(BuildTtsGroup());
        split.Panel2.Controls.Add(BuildSttGroup());

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_messageLabel);

        // Eklenme sırası: Fill önce, kenara yaslananlar sonra.
        Controls.Add(split);
        Controls.Add(statusStrip);
        Controls.Add(statusPanel);
    }

    private GroupBox BuildTtsGroup()
    {
        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        options.Controls.Add(new Label { Text = "Ses:", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        options.Controls.Add(_voiceBox);
        options.Controls.Add(_rateLabel);
        options.Controls.Add(_rateBar);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        buttons.Controls.AddRange(new Control[] { _speakButton, _pauseButton, _stopSpeakButton, _clearTtsButton });

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(options, 0, 0);
        table.Controls.Add(_ttsText, 0, 1);
        table.Controls.Add(buttons, 0, 2);

        var group = new GroupBox { Text = "Metinden Konuşmaya (Text-to-Speech)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        group.Controls.Add(table);
        return group;
    }

    private GroupBox BuildSttGroup()
    {
        var engineRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        engineRow.Controls.Add(new Label { Text = "Tanıma dili:", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        engineRow.Controls.Add(_recognizerBox);

        var levelRow = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        levelRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        levelRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        levelRow.Controls.Add(new Label { Text = "Mikrofon düzeyi:", AutoSize = true, Margin = new Padding(3, 3, 6, 3) }, 0, 0);
        levelRow.Controls.Add(_levelBar, 1, 0);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
        buttons.Controls.AddRange(new Control[] { _listenButton, _stopListenButton, _clearSttButton, _saveButton });

        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 130));
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.Controls.Add(engineRow, 0, 0);
        table.Controls.Add(levelRow, 0, 1);
        table.Controls.Add(_sttText, 0, 2);
        table.Controls.Add(_historyBox, 0, 3);
        table.Controls.Add(buttons, 0, 4);

        var group = new GroupBox { Text = "Konuşmadan Metne (Speech-to-Text)", Dock = DockStyle.Fill, Padding = new Padding(8) };
        group.Controls.Add(table);
        return group;
    }

    private void WireEvents()
    {
        _rateBar.ValueChanged += (_, _) => _rateLabel.Text = $"Hız: {_rateBar.Value}";

        _speakButton.Click += (_, _) => StartSpeaking();
        _pauseButton.Click += (_, _) => TogglePause();
        _stopSpeakButton.Click += (_, _) => StopSpeaking();
        _clearTtsButton.Click += (_, _) => _ttsText.Clear();

        _listenButton.Click += (_, _) => StartListening();
        _stopListenButton.Click += (_, _) => StopListening();
        _clearSttButton.Click += (_, _) => ClearTranscript();
        _saveButton.Click += (_, _) => SaveTranscript();

        // Servis olayları arka plan iş parçacıklarından gelir; arayüze UI iş parçacığında dokunulur.
        _stt.Recognized += entry => RunOnUi(() => OnRecognized(entry));
        _stt.AudioLevelChanged += level => RunOnUi(() => _levelBar.Value = Math.Clamp(level, 0, 100));
        _stt.Failed += message => RunOnUi(() =>
        {
            SetState(AppState.Idle);
            ShowError(message);
        });

        FormClosing += (_, _) =>
        {
            _stt.Dispose();
            _tts?.Stop();
            _tts?.Dispose();
        };
    }

    /// <summary>Ses ve konuşma tanıma motorlarını hazırlar; eksik olanlar için kullanıcıyı bilgilendirir.</summary>
    private void InitializeSpeech()
    {
        try
        {
            _tts = new TextToSpeechService();
            _tts.Completed += () => RunOnUi(() =>
            {
                // Durdurulan okumanın gecikmiş bitiş olayı, yeni başlayan okumayı "hazır" göstermesin.
                if (_tts is { IsBusy: false })
                {
                    SetState(AppState.Idle);
                }
            });
            _tts.Failed += message => RunOnUi(() =>
            {
                SetState(AppState.Idle);
                ShowError(message);
            });
            FillVoices();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or COMException)
        {
            _tts = null;
            SetMessage($"Ses çıkışı kullanılamıyor: {ex.Message}");
        }

        FillRecognizers();
    }

    private void FillVoices()
    {
        IReadOnlyList<VoiceInfo> voices = _tts!.GetVoices();
        foreach (VoiceInfo voice in voices)
        {
            _voiceBox.Items.Add(new ComboItem<string>(voice.Name, $"{voice.Name} ({voice.Culture.Name})"));
        }

        if (voices.Count == 0)
        {
            SetMessage("Yüklü ses bulunamadı; metin okutma çalışmayacak.");
            return;
        }

        int turkish = voices.ToList().FindIndex(v => v.Culture.TwoLetterISOLanguageName == "tr");
        _voiceBox.SelectedIndex = Math.Max(turkish, 0);
    }

    private void FillRecognizers()
    {
        IReadOnlyList<RecognizerInfo> recognizers;
        try
        {
            recognizers = SpeechToTextService.GetRecognizers();
        }
        catch (Exception ex) when (ex is InvalidOperationException or COMException)
        {
            SetMessage($"Konuşma tanıma motorları okunamadı: {ex.Message}");
            return;
        }

        foreach (RecognizerInfo info in recognizers)
        {
            _recognizerBox.Items.Add(new ComboItem<RecognizerInfo>(info, $"{info.Description} ({info.Culture.Name})"));
        }

        if (recognizers.Count > 0)
        {
            int turkish = recognizers.ToList().FindIndex(r => r.Culture.TwoLetterISOLanguageName == "tr");
            _recognizerBox.SelectedIndex = Math.Max(turkish, 0);
        }
        else
        {
            SetMessage("Yüklü konuşma tanıma motoru yok; \"Dinlemeyi Başlat\" bir hata mesajı gösterecek.");
        }
    }

    // --------------------------------------------------- Text-to-Speech işlemleri

    private void StartSpeaking()
    {
        if (_tts == null)
        {
            ShowError("Ses çıkışı kullanılamadığı için metin okutulamıyor.");
            return;
        }

        string? voiceName = (_voiceBox.SelectedItem as ComboItem<string>)?.Value;
        try
        {
            _tts.Speak(_ttsText.Text, voiceName, _rateBar.Value, 100);
        }
        catch (SpeechException ex)
        {
            ShowError(ex.Message);
            return;
        }

        SetState(AppState.Speaking);
    }

    private void TogglePause()
    {
        if (_tts == null)
        {
            return;
        }

        if (_state == AppState.Speaking)
        {
            _tts.Pause();
            SetState(AppState.Paused);
        }
        else if (_state == AppState.Paused)
        {
            _tts.Resume();
            SetState(AppState.Speaking);
        }
    }

    private void StopSpeaking()
    {
        _tts?.Stop();
        SetState(AppState.Idle);
    }

    // --------------------------------------------------- Speech-to-Text işlemleri

    private void StartListening()
    {
        var selected = _recognizerBox.SelectedItem as ComboItem<RecognizerInfo>;
        try
        {
            _stt.Start(selected?.Value);
        }
        catch (SpeechException ex)
        {
            ShowError(ex.Message);
            return;
        }

        SetState(AppState.Listening);
        SetMessage("Konuşabilirsiniz. Tanınan cümleler sağdaki metin alanına eklenir.");
    }

    private void StopListening()
    {
        _stt.Stop();
        SetState(AppState.Idle);
    }

    private void OnRecognized(RecognitionEntry entry)
    {
        _entries.Add(entry);
        _historyBox.Items.Add(entry.ToString());
        _historyBox.TopIndex = Math.Max(0, _historyBox.Items.Count - 1);
        _sttText.AppendText(entry.Text + Environment.NewLine);
    }

    private void ClearTranscript()
    {
        _entries.Clear();
        _historyBox.Items.Clear();
        _sttText.Clear();
    }

    private void SaveTranscript()
    {
        if (string.IsNullOrWhiteSpace(_sttText.Text))
        {
            MessageBox.Show(this, "Kaydedilecek metin yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Dönüştürülen metni kaydet",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = $"konusma-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            TextFileSaver.Save(dialog.FileName, _sttText.Text);
            SetMessage($"Kaydedildi: {dialog.FileName}");
        }
        catch (SpeechException ex)
        {
            ShowError(ex.Message);
        }
    }

    // ------------------------------------------------------------ Durum / arayüz

    /// <summary>Uygulama durumunu değiştirir; durum etiketini ve butonların etkinliğini günceller.</summary>
    private void SetState(AppState state)
    {
        _state = state;

        _stateLabel.Text = state.Describe();
        _stateLabel.BackColor = state switch
        {
            AppState.Speaking => Color.SeaGreen,
            AppState.Paused => Color.DarkOrange,
            AppState.Listening => Color.Firebrick,
            _ => Color.SlateGray
        };

        bool idle = state == AppState.Idle;
        bool speaking = state is AppState.Speaking or AppState.Paused;
        bool listening = state == AppState.Listening;

        _speakButton.Enabled = idle;
        _pauseButton.Enabled = speaking;
        _pauseButton.Text = state == AppState.Paused ? "Devam Et" : "Duraklat";
        _stopSpeakButton.Enabled = speaking;
        _clearTtsButton.Enabled = idle;
        _voiceBox.Enabled = idle;
        _rateBar.Enabled = idle;

        _listenButton.Enabled = idle;
        _stopListenButton.Enabled = listening;
        _recognizerBox.Enabled = idle;

        if (!listening)
        {
            _levelBar.Value = 0;
        }
    }

    private void SetMessage(string text) => _messageLabel.Text = text;

    private void ShowError(string message)
    {
        SetMessage(message);
        MessageBox.Show(this, message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void RunOnUi(Action action)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(action);
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
        {
            // Pencere kapanırken gelen olaylar yok sayılır.
        }
    }

    /// <summary>ComboBox'ta gösterilecek metin ile asıl değeri birlikte tutar.</summary>
    private sealed record ComboItem<T>(T Value, string Display)
    {
        public override string ToString() => Display;
    }
}
