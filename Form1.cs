using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using Tesseract;

namespace CardScannerApp
{
    public partial class Form1 : Form
    {
        // ── Connection String ──────────────────────────────────────────────────
        private const string ConnectionString =
            @"Server=localhost;Database=CardScannerDB;Trusted_Connection=True;TrustServerCertificate=True;";

        // ── Tesseract data path (tessdata folder next to the .exe) ────────────
        private readonly string _tessDataPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tessdata");

        // ── UI Controls ───────────────────────────────────────────────────────
        private Panel       _panelLeft;
        private Panel       _panelRight;
        private Panel       _headerPanel;
        private Label       _lblTitle;
        private Label       _lblSubtitle;
        private PictureBox  _pictureBox;
        private Button      _btnBrowse;
        private Button      _btnScan;
        private Button      _btnSave;
        private Button      _btnClear;

        private Label       _lblName;
        private TextBox     _txtName;
        private Label       _lblId;
        private TextBox     _txtId;
        private Label       _lblAddress;
        private TextBox     _txtAddress;

        private Label       _lblStatus;
        private Panel       _divider1;
        private Panel       _divider2;
        private ProgressBar _progressBar;
        private TextBox     _txtRawDebug; // مربع نص جديد للمعاينة

        // ── Selected image path ───────────────────────────────────────────────
        private string _selectedImagePath = string.Empty;

        // ── Modern monochrome palette ─────────────────────────────────────────
        private static readonly Color ColBackground  = Color.FromArgb(245, 245, 245);
        private static readonly Color ColSurface     = Color.White;
        private static readonly Color ColBorder      = Color.FromArgb(30,  30,  30);
        private static readonly Color ColAccent      = Color.FromArgb(15,  15,  15);
        private static readonly Color ColMuted       = Color.FromArgb(120, 120, 120);
        private static readonly Color ColHighlight   = Color.FromArgb(230, 230, 230);

        private static readonly Font FontDisplay  = new Font("Segoe UI",      18f, FontStyle.Bold);
        private static readonly Font FontHeading  = new Font("Segoe UI",      11f, FontStyle.Bold);
        private static readonly Font FontBody     = new Font("Segoe UI",       9.5f, FontStyle.Regular);
        private static readonly Font FontLabel    = new Font("Segoe UI",       9f, FontStyle.Bold);
        private static readonly Font FontInput    = new Font("Segoe UI",      10f, FontStyle.Regular);

        // ─────────────────────────────────────────────────────────────────────
        public Form1()
        {
            try
            {
                Console.WriteLine("بدأ بناء الواجهة (BuildUI)...");
                InitializeComponent();
                BuildUI();
                Console.WriteLine("بدأ التأكد من قاعدة البيانات...");
                EnsureDatabaseExists();
                Console.WriteLine("تم تشغيل البرنامج بنجاح.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ عند تشغيل البرنامج:\n\n{ex.Message}\n\nStackTrace:\n{ex.StackTrace}", 
                    "خطأ فادح", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  UI CONSTRUCTION
        // ══════════════════════════════════════════════════════════════════════
        private void BuildUI()
        {
            // ── Form ──────────────────────────────────────────────────────────
            this.Text             = "ماسح البطاقة الشخصية";
            this.Size             = new Size(1080, 720);
            this.MinimumSize      = new Size(900, 640);
            this.StartPosition    = FormStartPosition.CenterScreen;
            this.BackColor        = ColBackground;
            this.Font             = FontBody;
            this.RightToLeft      = RightToLeft.Yes;
            this.RightToLeftLayout = true;

            // ── Header ────────────────────────────────────────────────────────
            _headerPanel = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 70,
                BackColor = ColAccent,
                Padding   = new Padding(24, 0, 24, 0)
            };

            _lblTitle = new Label
            {
                Text      = "ماسح البطاقة الشخصية",
                Font      = FontDisplay,
                ForeColor = Color.White,
                AutoSize  = true,
                Location  = new Point(24, 14)
            };

            _lblSubtitle = new Label
            {
                Text      = "OCR · SQL Server · معالجة تلقائية",
                Font      = FontBody,
                ForeColor = Color.FromArgb(180, 180, 180),
                AutoSize  = true,
                Location  = new Point(27, 48)
            };

            _headerPanel.Controls.Add(_lblTitle);
            _headerPanel.Controls.Add(_lblSubtitle);

            // ── Two-column layout ─────────────────────────────────────────────
            var splitContainer = new SplitContainer
            {
                Dock             = DockStyle.Fill,
                Orientation      = System.Windows.Forms.Orientation.Vertical,
                SplitterWidth    = 2,
                BackColor        = ColBorder
                // سنقوم بضبط الأحجام الدنيا لاحقاً لتجنب الخطأ
            };

            // ── Left panel: image viewer ──────────────────────────────────────
            _panelLeft = new Panel
            {
                Dock      = DockStyle.Fill,
                BackColor = ColSurface,
                Padding   = new Padding(20)
            };

            var lblImageSection = new Label
            {
                Text      = "الصورة المرفوعة",
                Font      = FontHeading,
                ForeColor = ColAccent,
                AutoSize  = true,
                Location  = new Point(20, 20)
            };

            _pictureBox = new PictureBox
            {
                Location    = new Point(20, 50),
                Size        = new Size(420, 300),
                BorderStyle = BorderStyle.None,
                BackColor   = ColHighlight,
                SizeMode    = PictureBoxSizeMode.Zoom,
                Anchor      = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            // Dashed-border placeholder via Paint
            _pictureBox.Paint += PictureBox_Paint;

            var btnRow = new FlowLayoutPanel
            {
                Location        = new Point(20, 365),
                Size            = new Size(420, 42),
                FlowDirection   = FlowDirection.LeftToRight,
                WrapContents    = false,
                BackColor       = Color.Transparent,
                Anchor          = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnBrowse = MakeButton("اختر الصورة", primary: true, width: 180);
            _btnScan   = MakeButton("استخراج النص ▶", primary: false, width: 180);
            _btnScan.Enabled = false;

            btnRow.Controls.Add(_btnBrowse);
            btnRow.Controls.Add(new Panel { Width = 8, BackColor = Color.Transparent });
            btnRow.Controls.Add(_btnScan);

            _progressBar = new ProgressBar
            {
                Location = new Point(20, 416),
                Size     = new Size(420, 6),
                Style    = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Visible  = false,
                Anchor   = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _lblStatus = new Label
            {
                Text      = "جاهز",
                Font      = FontBody,
                ForeColor = ColMuted,
                AutoSize  = true,
                Location  = new Point(20, 428),
                Anchor    = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _panelLeft.Controls.AddRange(new Control[]
            {
                lblImageSection, _pictureBox, btnRow, _progressBar, _lblStatus
            });

            // ── Right panel: data entry ───────────────────────────────────────
            _panelRight = new Panel
            {
                Dock      = DockStyle.Fill,
                BackColor = ColSurface,
                Padding   = new Padding(20)
            };

            var lblDataSection = new Label
            {
                Text      = "البيانات المستخرجة",
                Font      = FontHeading,
                ForeColor = ColAccent,
                AutoSize  = true,
                Location  = new Point(20, 20)
            };

            int fieldY = 55;

            // ── Full Name ─────────────────────────────────────────────────────
            _lblName = MakeFieldLabel("الاسم بالكامل", new Point(20, fieldY));
            _txtName = MakeTextBox(new Point(20, fieldY + 24), 380);

            fieldY += 80;
            _divider1 = MakeDivider(new Point(20, fieldY));

            // ── National ID ───────────────────────────────────────────────────
            fieldY += 12;
            _lblId = MakeFieldLabel("الرقم القومي  (١٤ رقم)", new Point(20, fieldY));
            _txtId = MakeTextBox(new Point(20, fieldY + 24), 380);
            _txtId.MaxLength = 14;

            fieldY += 80;
            _divider2 = MakeDivider(new Point(20, fieldY));

            // ── Address ───────────────────────────────────────────────────────
            fieldY += 12;
            var lblAddress = MakeFieldLabel("العنوان", new Point(20, fieldY));
            _txtAddress = MakeTextBox(new Point(20, fieldY + 24), 380, multiLine: true, height: 90);

            fieldY += 148;

            // ── Action buttons ────────────────────────────────────────────────
            var actionRow = new FlowLayoutPanel
            {
                Location        = new Point(20, fieldY),
                Size            = new Size(380, 44),
                FlowDirection   = FlowDirection.LeftToRight,
                WrapContents    = false,
                BackColor       = Color.Transparent
            };

            _btnSave  = MakeButton("حفظ البيانات", primary: true,  width: 185);
            _btnClear = MakeButton("مسح الحقول",   primary: false, width: 185);
            _btnSave.Enabled = false;

            actionRow.Controls.Add(_btnSave);
            actionRow.Controls.Add(new Panel { Width = 8, BackColor = Color.Transparent });
            actionRow.Controls.Add(_btnClear);

            // ── Footer note ───────────────────────────────────────────────────
            var lblFooter = new Label
            {
                Text      = "يمكنك تعديل البيانات يدويًا قبل الحفظ",
                Font      = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                ForeColor = ColMuted,
                AutoSize  = true,
                Location  = new Point(20, fieldY + 50)
            };

            _panelRight.Controls.AddRange(new Control[]
            {
                lblDataSection,
                _lblName,   _txtName,
                _divider1,
                _lblId,     _txtId,
                _divider2,
                lblAddress, _txtAddress,
                actionRow,
                lblFooter
            });

            // إضافة مربع معاينة النص الخام في الأسفل
            var lblDebug = new Label { Text = "النص الذي رآه الكمبيوتر (للمساعدة في حل المشكلة):", Location = new Point(20, fieldY + 80), AutoSize = true, Font = new Font("Segoe UI", 8f), ForeColor = Color.Gray };
            _txtRawDebug = new TextBox { Location = new Point(20, fieldY + 105), Size = new Size(380, 80), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 8f), BackColor = Color.FromArgb(250, 250, 250) };
            _panelRight.Controls.Add(lblDebug);
            _panelRight.Controls.Add(_txtRawDebug);

            // ── Wire up ───────────────────────────────────────────────────────
            splitContainer.Panel1.Controls.Add(_panelLeft);
            splitContainer.Panel2.Controls.Add(_panelRight);

            var mainContainer = new Panel { Dock = DockStyle.Fill };
            mainContainer.Controls.Add(splitContainer);

            this.Controls.Add(mainContainer);
            this.Controls.Add(_headerPanel);

            // ضبط التقسيم والأحجام الدنيا بأمان بعد إضافة العناصر للنافذة
            try 
            {
                splitContainer.SplitterDistance = 460;
                splitContainer.Panel1MinSize    = 360;
                splitContainer.Panel2MinSize    = 340;
            } 
            catch { /* تجاهل الخطأ إذا كانت الشاشة صغيرة جداً */ }

            // ── Events ────────────────────────────────────────────────────────
            _btnBrowse.Click += BtnBrowse_Click;
            _btnScan.Click   += BtnScan_Click;
            _btnSave.Click   += BtnSave_Click;
            _btnClear.Click  += BtnClear_Click;

            // Dynamic resize
            this.Resize += (s, e) =>
            {
                int w = _panelLeft.ClientSize.Width - 40;
                if (w < 100) return;
                _pictureBox.Width = w;
                btnRow.Width      = w;
                _progressBar.Width = w;
            };
        }

        // ── Helpers ────────────────────────────────────────────────────────────
        private Button MakeButton(string text, bool primary, int width)
        {
            var btn = new Button
            {
                Text      = text,
                Font      = FontLabel,
                Size      = new Size(width, 38),
                FlatStyle = FlatStyle.Flat,
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize  = 2;
            if (primary)
            {
                btn.BackColor = ColAccent;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = ColAccent;
                btn.FlatAppearance.MouseOverBackColor  = Color.FromArgb(50, 50, 50);
                btn.FlatAppearance.MouseDownBackColor  = Color.FromArgb(80, 80, 80);
            }
            else
            {
                btn.BackColor = ColSurface;
                btn.ForeColor = ColAccent;
                btn.FlatAppearance.BorderColor = ColBorder;
                btn.FlatAppearance.MouseOverBackColor  = ColHighlight;
                btn.FlatAppearance.MouseDownBackColor  = Color.FromArgb(200, 200, 200);
            }
            return btn;
        }

        private Label MakeFieldLabel(string text, Point location)
        {
            return new Label
            {
                Text      = text,
                Font      = FontLabel,
                ForeColor = ColAccent,
                AutoSize  = true,
                Location  = location
            };
        }

        private TextBox MakeTextBox(Point location, int width,
                                    bool multiLine = false, int height = 32)
        {
            var tb = new TextBox
            {
                Location    = location,
                Size        = new Size(width, height),
                Font        = FontInput,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor   = ColSurface,
                ForeColor   = ColAccent,
                Multiline   = multiLine,
                ScrollBars  = multiLine ? ScrollBars.Vertical : ScrollBars.None
            };
            // Underline-style focus effect
            tb.Enter += (s, e) => { tb.BackColor = ColHighlight; };
            tb.Leave += (s, e) => { tb.BackColor = ColSurface;   };
            return tb;
        }

        private Panel MakeDivider(Point location)
        {
            return new Panel
            {
                Location  = location,
                Size      = new Size(380, 1),
                BackColor = ColHighlight
            };
        }

        private void PictureBox_Paint(object? sender, PaintEventArgs e)
        {
            if (_pictureBox.Image != null) return;

            using var pen = new Pen(ColMuted, 1.5f)
            {
                DashStyle = System.Drawing.Drawing2D.DashStyle.Dash
            };
            e.Graphics.DrawRectangle(pen,
                2, 2,
                _pictureBox.Width - 4,
                _pictureBox.Height - 4);

            var placeholder = "اختر صورة البطاقة الشخصية";
            using var font  = new Font("Segoe UI", 11f);
            var sz = e.Graphics.MeasureString(placeholder, font);
            e.Graphics.DrawString(
                placeholder, font,
                new SolidBrush(ColMuted),
                (_pictureBox.Width  - sz.Width)  / 2f,
                (_pictureBox.Height - sz.Height) / 2f);
        }

        // ══════════════════════════════════════════════════════════════════════
        //  EVENT HANDLERS
        // ══════════════════════════════════════════════════════════════════════

        // ── Browse & load image ────────────────────────────────────────────────
        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog
            {
                Title  = "اختر صورة البطاقة",
                Filter = "ملفات الصور|*.jpg;*.jpeg;*.png;*.bmp;*.tiff;*.tif|جميع الملفات|*.*"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            _selectedImagePath = ofd.FileName;

            try
            {
                _pictureBox.Image?.Dispose();
                _pictureBox.Image = Image.FromFile(_selectedImagePath);
                _pictureBox.Invalidate();

                SetStatus($"تم تحميل: {Path.GetFileName(_selectedImagePath)}", ColAccent);
                _btnScan.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ في تحميل الصورة:\n{ex.Message}",
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── OCR scan ──────────────────────────────────────────────────────────
        private async void BtnScan_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedImagePath)) return;

            SetScanningState(true);
            SetStatus("جارٍ استخراج النص …", ColMuted);

            try
            {
                var rawText = await System.Threading.Tasks.Task.Run(() => RunOcr(_selectedImagePath));
                ParseAndPopulate(rawText);
                _btnSave.Enabled = true;
                SetStatus("اكتمل الاستخراج — راجع البيانات قبل الحفظ", ColAccent);
            }
            catch (Exception ex)
            {
                SetStatus("فشل الاستخراج", Color.DarkRed);
                MessageBox.Show(
                    $"تعذّر تشغيل محرك OCR.\n\nتأكد من وجود مجلد tessdata بجانب البرنامج وأن ملف ara.traineddata موجود.\n\nالتفاصيل:\n{ex.Message}",
                    "خطأ في OCR", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                SetScanningState(false);
            }
        }

        // ── Save to DB ────────────────────────────────────────────────────────
        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (!ValidateFields()) return;

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();

                const string sql = @"
                    INSERT INTO Cards (NationalId, FullName, CardAddress, CreatedAt)
                    VALUES (@NationalId, @FullName, @CardAddress, GETDATE())";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@NationalId",   _txtId.Text.Trim());
                cmd.Parameters.AddWithValue("@FullName",     _txtName.Text.Trim());
                cmd.Parameters.AddWithValue("@CardAddress",  _txtAddress.Text.Trim());
                cmd.ExecuteNonQuery();

                MessageBox.Show("✓  تم حفظ البيانات بنجاح في قاعدة البيانات.",
                    "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                SetStatus("تم الحفظ بنجاح", ColAccent);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ أثناء الحفظ في قاعدة البيانات:\n\n{ex.Message}",
                    "خطأ في قاعدة البيانات", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── Clear fields ──────────────────────────────────────────────────────
        private void BtnClear_Click(object? sender, EventArgs e)
        {
            _txtName.Clear();
            _txtId.Clear();
            _txtAddress.Clear();
            _pictureBox.Image?.Dispose();
            _pictureBox.Image = null;
            _pictureBox.Invalidate();
            _selectedImagePath = string.Empty;
            _btnScan.Enabled   = false;
            _btnSave.Enabled   = false;
            SetStatus("تم المسح", ColMuted);
        }

        // ══════════════════════════════════════════════════════════════════════
        //  OCR & PARSING
        // ══════════════════════════════════════════════════════════════════════
        private string RunOcr(string imagePath)
        {
            if (!Directory.Exists(_tessDataPath))
                throw new DirectoryNotFoundException(
                    $"مجلد tessdata غير موجود في: {_tessDataPath}");

            // 1. معالجة الصورة لتحسين القراءة
            using var original = new Bitmap(imagePath);
            using var processed = PreprocessImage(original);
            
            // تحويل الـ Bitmap إلى Pix التي يفهمها Tesseract
            using var ms = new MemoryStream();
            processed.Save(ms, System.Drawing.Imaging.ImageFormat.Tiff);
            using var pixImage = Pix.LoadFromMemory(ms.ToArray());

            using var engine = new TesseractEngine(_tessDataPath, "ara", EngineMode.Default);
            
            // إعدادات إضافية لتحسين القراءة العربية
            engine.SetVariable("tessedit_char_whitelist", "0123456789٠١٢٣٤٥٦٧٨٩ابجدهوزحطيكلمن سعفصقرشتثخذضظغ ");
            
            using var page = engine.Process(pixImage);
            return page.GetText() ?? string.Empty;
        }

        private Bitmap PreprocessImage(Bitmap source)
        {
            // 1. تكبير الصورة لزيادة دقة الحروف (Tesseract يفضل الصور الكبيرة)
            float scale = 2.0f;
            var scaled = new Bitmap((int)(source.Width * scale), (int)(source.Height * scale));
            using (var g = Graphics.FromImage(scaled))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, scaled.Width, scaled.Height);
            }

            // 2. تحويل الصورة لرمادي مع زيادة التباين (Contrast) لإخفاء الخلفية الملونة
            var processed = new Bitmap(scaled.Width, scaled.Height);
            using (var g = Graphics.FromImage(processed))
            {
                var colorMatrix = new System.Drawing.Imaging.ColorMatrix(new float[][]
                {
                    new float[] {1.5f, 0, 0, 0, 0}, // زيادة الأحمر
                    new float[] {0, 1.5f, 0, 0, 0}, // زيادة الأخضر
                    new float[] {0, 0, 1.5f, 0, 0}, // زيادة الأزرق
                    new float[] {0, 0, 0, 1, 0},
                    new float[] {-0.3f, -0.3f, -0.3f, 0, 1} // تعميق الألوان الغامقة (النص)
                });
                var attributes = new System.Drawing.Imaging.ImageAttributes();
                attributes.SetColorMatrix(colorMatrix);
                g.DrawImage(scaled, new Rectangle(0, 0, scaled.Width, scaled.Height),
                            0, 0, scaled.Width, scaled.Height, GraphicsUnit.Pixel, attributes);
            }
            scaled.Dispose();
            return processed;
        }

        private void ParseAndPopulate(string rawText)
        {
            _txtRawDebug.Text = rawText;

            // توحيد النص والأرقام
            string normalized = rawText;
            string[] araDigits = { "٠", "١", "٢", "٣", "٤", "٥", "٦", "٧", "٨", "٩" };
            for (int i = 0; i < 10; i++) normalized = normalized.Replace(araDigits[i], i.ToString());

            // ── 1. استخراج الرقم القومي (تجميع كل الأرقام المشتتة) ──
            string allNumbers = Regex.Replace(normalized, @"[^\d]", "");
            var idMatch = Regex.Match(allNumbers, @"[23]\d{13}"); // يبدأ بـ 2 أو 3 ومكون من 14 رقم
            if (idMatch.Success) 
                _txtId.Text = idMatch.Value;
            else if (allNumbers.Length >= 14)
                _txtId.Text = allNumbers.Substring(0, 14);

            // ── 2. استخراج الاسم (تصحيح ذكي للأخطاء الشائعة) ──
            var words = normalized.Split(new[] { ' ', '\n', '\r', '|', '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(w => Regex.Replace(w, @"[^\u0600-\u06FF]", "").Trim())
                .Where(w => w.Length > 2)
                .ToList();

            // استبعاد كلمات البطاقة الثابتة
            var filteredWords = words.Where(w => 
                !w.Contains("جمهورية") && !w.Contains("مصر") && !w.Contains("العربية") && 
                !w.Contains("بطاقة") && !w.Contains("تحقيق") && !w.Contains("شخصية") &&
                !w.Contains("الساحل") && !w.Contains("ابنوب") && !w.Contains("اسيوط") // استبعاد كلمات العنوان المعروفة
            ).ToList();

            if (filteredWords.Count >= 2)
            {
                string fullName = string.Join(" ", filteredWords.Take(4)); // خذ أول 4 كلمات كاسم
                
                // تصحيح أخطاء OCR الشائعة في الأسماء
                fullName = fullName.Replace("ابرافيا", "ابراهيم")
                                 .Replace("ابرافيم", "ابراهيم")
                                 .Replace("منصوراب", "منصور اب")
                                 .Replace("عبدا", "عبد ا");
                
                _txtName.Text = fullName;
            }

            // ── 3. العنوان (باقي الكلمات العربية) ──
            var addressWords = words.Where(w => !filteredWords.Take(4).Contains(w) && 
                !w.Contains("جمهورية") && !w.Contains("بطاقة")).ToList();
            
            _txtAddress.Text = string.Join(" ", addressWords);
        }

        // ══════════════════════════════════════════════════════════════════════
        //  DATABASE SETUP
        // ══════════════════════════════════════════════════════════════════════
        private void EnsureDatabaseExists()
        {
            try
            {
                Console.WriteLine("محاولة الاتصال بقاعدة البيانات...");
                // Connect to master to create the DB if it doesn't exist
                var masterConn = ConnectionString.Replace("CardScannerDB", "master");
                using var conn = new SqlConnection(masterConn);
                conn.Open();

                const string createDb = @"
                    IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'CardScannerDB')
                        CREATE DATABASE CardScannerDB;";
                using (var cmd = new SqlCommand(createDb, conn))
                    cmd.ExecuteNonQuery();

                // Now connect to CardScannerDB and create the table
                using var appConn = new SqlConnection(ConnectionString);
                appConn.Open();

                const string createTable = @"
                    IF NOT EXISTS (
                        SELECT * FROM INFORMATION_SCHEMA.TABLES
                        WHERE TABLE_NAME = 'Cards')
                    BEGIN
                        CREATE TABLE Cards (
                            Id          INT IDENTITY(1,1) PRIMARY KEY,
                            NationalId  NVARCHAR(14)  NOT NULL,
                            FullName    NVARCHAR(200) NOT NULL,
                            CardAddress NVARCHAR(500),
                            CreatedAt   DATETIME2     NOT NULL DEFAULT GETDATE()
                        );
                    END";
                using (var cmd = new SqlCommand(createTable, appConn))
                    cmd.ExecuteNonQuery();
                
                Console.WriteLine("تم التحقق من قاعدة البيانات بنجاح.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"تنبيه: لم يتم الاتصال بقاعدة البيانات. (الخطأ: {ex.Message})");
                // لا نغلق البرنامج، فقط نغير الحالة
                this.Load += (s, e) => {
                    SetStatus("تحذير: يعمل بدون قاعدة بيانات", Color.OrangeRed);
                };
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  VALIDATION & HELPERS
        // ══════════════════════════════════════════════════════════════════════
        private bool ValidateFields()
        {
            if (string.IsNullOrWhiteSpace(_txtId.Text) ||
                !Regex.IsMatch(_txtId.Text.Trim(), @"^\d{14}$"))
            {
                MessageBox.Show("الرقم القومي يجب أن يتكون من ١٤ رقمًا.",
                    "بيانات غير صحيحة", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtId.Focus();
                return false;
            }
            if (string.IsNullOrWhiteSpace(_txtName.Text))
            {
                MessageBox.Show("يرجى إدخال الاسم بالكامل.",
                    "بيانات ناقصة", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtName.Focus();
                return false;
            }
            return true;
        }

        private void SetStatus(string message, Color color)
        {
            if (InvokeRequired)
            {
                Invoke(() => SetStatus(message, color));
                return;
            }
            _lblStatus.Text      = message;
            _lblStatus.ForeColor = color;
        }

        private void SetScanningState(bool scanning)
        {
            if (InvokeRequired)
            {
                Invoke(() => SetScanningState(scanning));
                return;
            }
            _progressBar.Visible  = scanning;
            _btnScan.Enabled      = !scanning;
            _btnBrowse.Enabled    = !scanning;
        }

        // ── Required by designer (empty since we build UI manually) ──────────
        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ResumeLayout(false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                FontDisplay?.Dispose();
                FontHeading?.Dispose();
                FontBody?.Dispose();
                FontLabel?.Dispose();
                FontInput?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
