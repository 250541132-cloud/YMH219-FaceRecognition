using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace FaceRecognition;

public partial class Form1 : Form
{
    private const double Esik = 55; // Bu değerin altı "Bilinmiyor" olur, test sonrası ayarlanabilir

    private VideoCapture? _capture;
    private CascadeClassifier? _cascade;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 40 };
    private readonly List<(string Label, float[] Features)> _samples = new();
    private readonly string _samplesDir = Path.Combine(AppContext.BaseDirectory, "Samples");
    private Mat? _lastFace;

    private PictureBox _pic = null!;
    private Button _btnStart = null!, _btnStop = null!, _btnImage = null!, _btnAdd = null!;
    private TextBox _txtLabel = null!;
    private Label _lblResult = null!, _lblStatus = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();
        LoadCascade();
        LoadSamples();
        _timer.Tick += Timer_Tick;
        FormClosing += (_, _) => StopCamera();
    }

    // ---------- Arayüz ----------
    private void BuildUi()
    {
        Text = "YMH219 - Yüz Algılama ve Tanıma";
        ClientSize = new System.Drawing.Size(840, 540);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        _pic = new PictureBox
        {
            Left = 10,
            Top = 10,
            Width = 640,
            Height = 480,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = System.Drawing.Color.Black
        };

        _btnStart = new Button { Text = "Kamera Başlat", Left = 665, Top = 10, Width = 160, Height = 35 };
        _btnStop = new Button { Text = "Kamera Durdur", Left = 665, Top = 55, Width = 160, Height = 35, Enabled = false };
        _btnImage = new Button { Text = "Görüntü Seç", Left = 665, Top = 100, Width = 160, Height = 35 };

        var lbl = new Label { Text = "Kişi etiketi (örnek eklemek için):", Left = 665, Top = 160, Width = 170 };
        _txtLabel = new TextBox { Left = 665, Top = 183, Width = 160 };
        _btnAdd = new Button { Text = "Örnek Ekle", Left = 665, Top = 213, Width = 160, Height = 35 };

        _lblResult = new Label
        {
            Text = "Sonuç: -",
            Left = 665,
            Top = 270,
            Width = 165,
            Height = 120,
            Font = new System.Drawing.Font("Segoe UI", 11, System.Drawing.FontStyle.Bold)
        };
        _lblStatus = new Label { Text = "Hazır", Left = 10, Top = 500, Width = 820 };

        _btnStart.Click += (_, _) => StartCamera();
        _btnStop.Click += (_, _) => StopCamera();
        _btnImage.Click += (_, _) => PickImage();
        _btnAdd.Click += (_, _) => AddSample();

        Controls.AddRange(new Control[] { _pic, _btnStart, _btnStop, _btnImage, lbl, _txtLabel, _btnAdd, _lblResult, _lblStatus });
    }

    // ---------- Model ve örnekler ----------
    private void LoadCascade()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Models", "haarcascade_frontalface_default.xml");
        if (!File.Exists(path))
        {
            MessageBox.Show("Model dosyası bulunamadı:\n" + path, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        _cascade = new CascadeClassifier(path);
        if (_cascade.Empty())
        {
            MessageBox.Show("Model dosyası yüklenemedi.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _cascade = null;
        }
    }

    private void LoadSamples()
    {
        if (!Directory.Exists(_samplesDir)) return;
        foreach (var dir in Directory.GetDirectories(_samplesDir))
        {
            string label = Path.GetFileName(dir);
            foreach (var file in Directory.GetFiles(dir, "*.png"))
            {
                using var img = Cv2.ImRead(file, ImreadModes.Grayscale);
                if (!img.Empty()) _samples.Add((label, ExtractFeatures(img)));
            }
        }
        _lblStatus.Text = $"{_samples.Count} örnek yüklendi.";
    }

    // ---------- Kamera ----------
    private void StartCamera()
    {
        if (_cascade == null) { MessageBox.Show("Model yüklenmediği için kamera başlatılamadı."); return; }
        try
        {
            _capture = new VideoCapture(0);
            if (!_capture.IsOpened())
            {
                _capture.Dispose(); _capture = null;
                MessageBox.Show("Kamera açılamadı. Bağlı olduğundan ve izinlerin açık olduğundan emin olun.", "Hata");
                return;
            }
            _timer.Start();
            _btnStart.Enabled = false; _btnStop.Enabled = true;
            _lblStatus.Text = "Kamera çalışıyor...";
        }
        catch (Exception ex) { MessageBox.Show("Kamera hatası: " + ex.Message); }
    }

    private void StopCamera()
    {
        _timer.Stop();
        _capture?.Dispose();
        _capture = null;
        _btnStart.Enabled = true; _btnStop.Enabled = false;
        _lblStatus.Text = "Kamera durduruldu.";
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_capture == null) return;
        using var frame = new Mat();
        if (!_capture.Read(frame) || frame.Empty()) return;
        ProcessFrame(frame);
        ShowMat(frame);
    }

    private void ShowMat(Mat frame)
    {
        var old = _pic.Image;
        _pic.Image = BitmapConverter.ToBitmap(frame);
        old?.Dispose();
    }

    // ---------- Görüntü seçme ----------
    private void PickImage()
    {
        using var ofd = new OpenFileDialog { Filter = "Resimler|*.jpg;*.jpeg;*.png;*.bmp" };
        if (ofd.ShowDialog() != DialogResult.OK) return;
        if (_cascade == null) { MessageBox.Show("Model yüklenmediği için işlem yapılamadı."); return; }

        StopCamera();
        using var img = Cv2.ImRead(ofd.FileName);
        if (img.Empty()) { MessageBox.Show("Resim okunamadı."); return; }
        ProcessFrame(img);
        ShowMat(img);
        _lblStatus.Text = "Resim: " + Path.GetFileName(ofd.FileName);
    }

    // ---------- Algılama + tanıma ----------
    private void ProcessFrame(Mat frame)
    {
        _lastFace?.Dispose();
        _lastFace = null;
        if (_cascade == null) return;

        using var gray = new Mat();
        Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
        Cv2.EqualizeHist(gray, gray);

        var faces = _cascade.DetectMultiScale(gray, 1.1, 5, HaarDetectionTypes.ScaleImage, new OpenCvSharp.Size(80, 80));

        string result = faces.Length == 0 ? "Yüz bulunamadı" : "";
        int bestArea = 0;
        foreach (var r in faces)
        {
            using var face = new Mat(gray, r);
            var (label, conf) = Predict(ExtractFeatures(face));

            Cv2.Rectangle(frame, r, Scalar.LimeGreen, 2);
            string asciiLabel = label == "Bilinmiyor" ? "Bilinmiyor" : label;
            Cv2.PutText(frame, $"{asciiLabel} %{conf:F0}", new OpenCvSharp.Point(r.X, Math.Max(15, r.Y - 8)),
                HersheyFonts.HersheySimplex, 0.6, Scalar.LimeGreen, 2);

            if (r.Width * r.Height > bestArea)
            {
                bestArea = r.Width * r.Height;
                _lastFace?.Dispose();
                _lastFace = face.Clone();
            }
            result += $"{label}\nGüven: %{conf:F0}\n";
        }
        _lblResult.Text = "Sonuç:\n" + result;
    }

    private (string Label, double Confidence) Predict(float[] features)
    {
        if (_samples.Count == 0) return ("Örnek yok", 0);
        string best = "";
        double bestScore = -1;
        foreach (var s in _samples)
        {
            double score = Similarity(features, s.Features);
            if (score > bestScore) { bestScore = score; best = s.Label; }
        }
        return bestScore < Esik ? ("Bilinmiyor", bestScore) : (best, bestScore);
    }

    // Yüzü 100x100'e küçült, 4x4 hücreye böl, her hücrenin histogramını çıkar
    private static float[] ExtractFeatures(Mat grayFace)
    {
        using var resized = new Mat();
        Cv2.Resize(grayFace, resized, new OpenCvSharp.Size(100, 100));
        var list = new List<float>();
        const int cell = 25;
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                using var roi = new Mat(resized, new Rect(x * cell, y * cell, cell, cell));
                using var hist = new Mat();
                Cv2.CalcHist(new[] { roi }, new[] { 0 }, null, hist, 1, new[] { 16 }, new[] { new Rangef(0, 256) });
                Cv2.Normalize(hist, hist, 1, 0, NormTypes.L1);
                hist.GetArray(out float[] arr);
                list.AddRange(arr);
            }
        }
        return list.ToArray();
    }

    // Histogram kesişimi: 0-100 arası benzerlik
    private static double Similarity(float[] a, float[] b)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++) sum += Math.Min(a[i], b[i]);
        return sum / 16.0 * 100;
    }

    // ---------- Örnek ekleme ----------
    private void AddSample()
    {
        string label = _txtLabel.Text.Trim();
        if (label.Length == 0) { MessageBox.Show("Önce bir kişi etiketi yazın."); return; }
        if (_lastFace == null || _lastFace.Empty()) { MessageBox.Show("Şu an algılanmış bir yüz yok."); return; }

        try
        {
            string dir = Path.Combine(_samplesDir, label);
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
            Cv2.ImWrite(file, _lastFace);
            _samples.Add((label, ExtractFeatures(_lastFace)));
            _lblStatus.Text = $"'{label}' için örnek eklendi. Toplam örnek: {_samples.Count}";
        }
        catch (Exception ex) { MessageBox.Show("Örnek kaydedilemedi: " + ex.Message); }
    }
}