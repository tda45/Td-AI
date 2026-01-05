#nullable disable
using System;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics; 
using System.Media; 
using System.Collections.Generic; 
using System.Net.NetworkInformation; 
using System.Runtime.InteropServices; 

namespace TdAI_Proje
{
    public partial class Form1 : Form
    {
        // ====================================================
        // 🚀 Td AI - V1.0 (RESMİ TAM SÜRÜM)
        // ====================================================

        // 🔑 API
        private static readonly string ApiKey = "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"; 
        private static readonly string ApiUrl = "https://api.groq.com/openai/v1/chat/completions";

        // DEĞİŞKENLER
        private List<dynamic> sohbetGecmisiListesi = new List<dynamic>();
        private string kayitKlasoru = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Td AI-Sohbet Geçmişi");
        private string aktifDosyaYolu = "";
        private string yuklenenDosyaIcerigi = "";
        private string hedeflenenYazi = "";
        private int yazimIndeksi = 0;
        
        // DURUM
        private bool sesEfektiAcik = true;
        private bool tamEkranMi = false;
        private bool saatModuAktif = false;
        private bool panicModuAktif = false; 
        private double yaraticilikSeviyesi = 0.6; 
        private int maxTokenSayisi = 1024;
        private float fontBuyuklugu = 11f;
        private Color temaRengi = Color.Crimson; 

        // PERFORMANS
        private PerformanceCounter cpuSayaci;

        // ZAMANLAYICILAR
        private System.Windows.Forms.Timer tmrAcilis;
        private System.Windows.Forms.Timer tmrYazim;
        private System.Windows.Forms.Timer tmrSistemBilgi;
        private System.Windows.Forms.Timer tmrSaatModu;
        private System.Windows.Forms.Timer tmrPanicAnimasyon; 

        // ARAYÜZ
        private RichTextBox txtGecmis;
        private TextBox txtMesaj;
        private Button btnGonder;
        private Button btnDosyaYukle;
        private Button btnTamEkran;
        private Label lblDurum;
        private Label lblSistemBilgi;
        private Label lblKelimeSayaci; 
        private Panel pnlUstMenu;
        private NotifyIcon sistemTepsisi;
        
        // MOD PANELLERİ
        private Panel pnlSaatModu; 
        private Label lblDevSaat;
        private Label lblDevTarih;
        private Label lblPilDurumu;

        private Panel pnlPanicModu; 
        private Label lblUpdateText;
        private Label lblYuzde;

        private Panel pnlKomutPaleti; 
        private TextBox txtKomut;

        private Panel pnlAyarlar;
        private CheckBox chkUstteKal;
        private CheckBox chkSesler;
        private ComboBox cmbKisilik; 
        private TextBox txtOzelPrompt; 
        private TrackBar trkYaraticilik;
        private Label lblYaraticilikDeger;
        private NumericUpDown nudToken; 
        private TrackBar trkSaydamlik; 
        private Button btnYeniSohbet; 
        private Button btnGecmisYukle; 
        private Button btnHtmlKaydet; 
        private Button btnTemaDegistir; 

        public Form1()
        {
            this.Text = "Td AI - V1.0"; // 🔥 İSİM GÜNCELLENDİ
            this.Size = new Size(1000, 900); 
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(10, 10, 10); 
            this.Opacity = 0;
            this.Icon = OzelIconYap(temaRengi);
            this.KeyPreview = true; 

            try { cpuSayaci = new PerformanceCounter("Processor", "% Processor Time", "_Total"); } catch {}
            
            InitTrayIcon(); 
            ArayuzuKur();
            SaatModuArayuzunuKur(); 
            PanicModuArayuzunuKur(); 
            KomutPaletiniKur();     
            
            KayitSisteminiBaslat(); 
            AnimasyonlariBaslat();
            
            this.KeyDown += Form1_KeyDown;
            this.FormClosing += Form1_FormClosing; 
            this.MouseWheel += Form1_MouseWheel;
        }

        // --- ARAYÜZ GİZLEME (FULLSCREEN MODLARI İÇİN) ---
        private void AnaArayuzuGizle(bool gizle)
        {
            pnlUstMenu.Visible = !gizle;
            txtGecmis.Visible = !gizle;
            txtMesaj.Visible = !gizle;
            btnGonder.Visible = !gizle;
            lblSistemBilgi.Visible = !gizle;
            lblKelimeSayaci.Visible = !gizle;
        }

        // --- F5 SAAT MODU ---
        private void SaatModuGecis()
        {
            saatModuAktif = !saatModuAktif;
            if (saatModuAktif)
            {
                AnaArayuzuGizle(true);
                pnlSaatModu.Visible = true;
                pnlSaatModu.BringToFront();
                tmrSaatModu.Start();
                if (!tamEkranMi) TamEkranGecis(); 
            }
            else
            {
                pnlSaatModu.Visible = false;
                tmrSaatModu.Stop();
                AnaArayuzuGizle(false);
            }
        }

        // --- F12 PANİK MODU ---
        private void PanicModuGecis()
        {
            panicModuAktif = !panicModuAktif;
            if (panicModuAktif)
            {
                AnaArayuzuGizle(true);
                pnlPanicModu.Visible = true;
                pnlPanicModu.BringToFront();
                tmrPanicAnimasyon.Start();
                this.FormBorderStyle = FormBorderStyle.None;
                this.WindowState = FormWindowState.Maximized;
                this.TopMost = true; 
                Cursor.Hide(); 
            }
            else
            {
                pnlPanicModu.Visible = false;
                tmrPanicAnimasyon.Stop();
                AnaArayuzuGizle(false);
                this.FormBorderStyle = FormBorderStyle.Sizable;
                this.WindowState = FormWindowState.Normal;
                this.TopMost = chkUstteKal.Checked; 
                Cursor.Show(); 
            }
        }

        // --- TEPSİ (SAĞ TIK DÜZELTİLDİ) ---
        private void InitTrayIcon()
        {
            sistemTepsisi = new NotifyIcon();
            sistemTepsisi.Icon = this.Icon;
            sistemTepsisi.Text = "Td AI V1.0";
            sistemTepsisi.Visible = true;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Sohbeti Aç", null, (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; });
            menu.Items.Add("KAPAT ❌", null, (s, e) => { sistemTepsisi.Visible = false; Environment.Exit(0); });
            sistemTepsisi.ContextMenuStrip = menu;
            sistemTepsisi.DoubleClick += (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; };
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; this.Hide(); sistemTepsisi.ShowBalloonTip(1000, "Td AI", "Arka planda çalışıyor.", ToolTipIcon.Info); }
        }

        // --- KAYIT SİSTEMİ (V1.0) ---
        private void KayitSisteminiBaslat() { if (!Directory.Exists(kayitKlasoru)) Directory.CreateDirectory(kayitKlasoru); YeniSohbetOlustur(); }
        private void YeniSohbetOlustur() { aktifDosyaYolu = Path.Combine(kayitKlasoru, $"Sohbet_{DateTime.Now:yyyyMMdd_HHmmss}.txt"); File.WriteAllText(aktifDosyaYolu, $"--- Td AI V1.0 Başlangıç: {DateTime.Now} ---\n\n"); txtGecmis.Clear(); sohbetGecmisiListesi.Clear(); lblDurum.Text = "Yeni Oturum"; lblDurum.ForeColor = Color.Lime; }
        private void SohbeteKaydet(string kim, string mesaj) { try { File.AppendAllText(aktifDosyaYolu, $"{kim}: {mesaj}\n\n"); } catch { } }

        // --- ARAYÜZ KURULUMU ---
        private void ArayuzuKur()
        {
            Color panelRenk = Color.FromArgb(30, 5, 5);
            pnlUstMenu = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.FromArgb(30, 30, 30) }; this.Controls.Add(pnlUstMenu);
            btnDosyaYukle = StilButon("📂 DOSYA", 10, 8, 100, Color.FromArgb(60, 60, 60)); btnDosyaYukle.Click += BtnDosyaYukle_Click; pnlUstMenu.Controls.Add(btnDosyaYukle);
            
            Button btnAyarlar = StilButon("⚙️", this.ClientSize.Width - 60, 8, 40, Color.DimGray); btnAyarlar.Anchor = AnchorStyles.Top | AnchorStyles.Right; btnAyarlar.Click += (s, e) => pnlAyarlar.Visible = !pnlAyarlar.Visible; pnlUstMenu.Controls.Add(btnAyarlar);
            btnTamEkran = StilButon("⛶", this.ClientSize.Width - 110, 8, 40, Color.FromArgb(20, 20, 20)); btnTamEkran.Anchor = AnchorStyles.Top | AnchorStyles.Right; btnTamEkran.Click += (s, e) => TamEkranGecis(); pnlUstMenu.Controls.Add(btnTamEkran);
            
            lblDurum = new Label { Text = "Sistem: V1.0 AKTİF", Location = new Point(130, 15), AutoSize = true, ForeColor = temaRengi, Font = new Font("Segoe UI", 10, FontStyle.Bold) }; pnlUstMenu.Controls.Add(lblDurum);

            txtGecmis = new RichTextBox(); txtGecmis.Location = new Point(20, 70); txtGecmis.Size = new Size(this.ClientSize.Width - 40, this.ClientSize.Height - 160); txtGecmis.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right; txtGecmis.BackColor = panelRenk; txtGecmis.ForeColor = Color.Gainsboro; txtGecmis.Font = new Font("Consolas", fontBuyuklugu); txtGecmis.BorderStyle = BorderStyle.None; txtGecmis.ReadOnly = true; this.Controls.Add(txtGecmis);
            lblSistemBilgi = new Label(); lblSistemBilgi.Text = "..."; lblSistemBilgi.ForeColor = Color.Gray; lblSistemBilgi.Font = new Font("Consolas", 9); lblSistemBilgi.AutoSize = false; lblSistemBilgi.TextAlign = ContentAlignment.MiddleRight; lblSistemBilgi.Size = new Size(400, 20); lblSistemBilgi.Location = new Point(this.ClientSize.Width - 420, this.ClientSize.Height - 85); lblSistemBilgi.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; this.Controls.Add(lblSistemBilgi);
            lblKelimeSayaci = new Label { Text = "Sözcük: 0", ForeColor = Color.DimGray, Location = new Point(20, this.ClientSize.Height - 85), AutoSize = true, Anchor = AnchorStyles.Bottom | AnchorStyles.Left }; this.Controls.Add(lblKelimeSayaci);
            txtMesaj = new TextBox(); txtMesaj.Location = new Point(20, this.ClientSize.Height - 50); txtMesaj.Size = new Size(this.ClientSize.Width - 160, 32); txtMesaj.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right; txtMesaj.Font = new Font("Segoe UI", 12); txtMesaj.BackColor = Color.FromArgb(50, 10, 10); txtMesaj.ForeColor = Color.White; txtMesaj.BorderStyle = BorderStyle.FixedSingle; txtMesaj.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnGonder.PerformClick(); } };
            txtMesaj.TextChanged += (s, e) => { int kelime = txtMesaj.Text.Split(new char[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length; lblKelimeSayaci.Text = $"Sözcük: {kelime} | Karakter: {txtMesaj.Text.Length}"; }; this.Controls.Add(txtMesaj);
            btnGonder = StilButon("GÖNDER", this.ClientSize.Width - 130, this.ClientSize.Height - 52, 110, temaRengi); btnGonder.Anchor = AnchorStyles.Bottom | AnchorStyles.Right; btnGonder.Click += BtnGonder_Click; this.Controls.Add(btnGonder);
            
            AyarlarPaneliniKur();
        }

        private void AyarlarPaneliniKur()
        {
            pnlAyarlar = new Panel { Size = new Size(270, 620), BackColor = Color.FromArgb(25, 25, 25), Visible = false, BorderStyle = BorderStyle.FixedSingle }; pnlAyarlar.Anchor = AnchorStyles.Top | AnchorStyles.Right; pnlAyarlar.Location = new Point(this.ClientSize.Width - 300, 60); this.Controls.Add(pnlAyarlar); pnlAyarlar.BringToFront();
            int y = 10;
            pnlAyarlar.Controls.Add(new Label { Text = "V1.0 AYARLAR", ForeColor = Color.White, Location = new Point(10, y), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold) }); // 🔥
            y += 30; btnYeniSohbet = StilButon("➕ Yeni", 15, y, 230, Color.SeaGreen); btnYeniSohbet.Click += (s, e) => { YeniSohbetOlustur(); pnlAyarlar.Visible = false; }; pnlAyarlar.Controls.Add(btnYeniSohbet);
            y += 40; btnGecmisYukle = StilButon("📂 Geçmiş", 15, y, 230, Color.DarkGoldenrod); btnGecmisYukle.Click += BtnGecmisYukle_Click; pnlAyarlar.Controls.Add(btnGecmisYukle);
            y += 40; btnHtmlKaydet = StilButon("🌐 HTML", 15, y, 230, Color.Teal); btnHtmlKaydet.Click += (s, e) => HtmlOlarakKaydet(); pnlAyarlar.Controls.Add(btnHtmlKaydet);
            y += 40; btnTemaDegistir = StilButon("🎨 Renk", 15, y, 230, Color.Purple); btnTemaDegistir.Click += (s, e) => TemaDegistir(); pnlAyarlar.Controls.Add(btnTemaDegistir);
            y += 45; pnlAyarlar.Controls.Add(new Label { Text = "Karakter:", ForeColor = Color.Silver, Location = new Point(12, y), AutoSize = true });
            y += 20; cmbKisilik = new ComboBox(); cmbKisilik.Items.AddRange(new object[] { "Kıdemli Yazılımcı", "Eğlenceli Kanka", "Hackerman", "Agresif", "Sohbet", "ÖZEL" }); cmbKisilik.SelectedIndex = 0; cmbKisilik.Location = new Point(15, y); cmbKisilik.Size = new Size(230, 25); cmbKisilik.SelectedIndexChanged += (s, e) => { txtOzelPrompt.Enabled = cmbKisilik.SelectedItem.ToString() == "ÖZEL"; }; pnlAyarlar.Controls.Add(cmbKisilik);
            y += 30; txtOzelPrompt = new TextBox { Location = new Point(15, y), Size = new Size(230, 25), Enabled = false, Text = "Talimat...", BackColor = Color.White }; pnlAyarlar.Controls.Add(txtOzelPrompt);
            y += 35; pnlAyarlar.Controls.Add(new Label { Text = "Yaratıcılık:", ForeColor = Color.Silver, Location = new Point(12, y), AutoSize = true });
            y += 20; trkYaraticilik = new TrackBar { Location = new Point(10, y), Size = new Size(180, 45), Minimum = 1, Maximum = 10, Value = 6, TickStyle = TickStyle.None }; trkYaraticilik.Scroll += (s, e) => { yaraticilikSeviyesi = trkYaraticilik.Value / 10.0; lblYaraticilikDeger.Text = $"%{trkYaraticilik.Value * 10}"; }; pnlAyarlar.Controls.Add(trkYaraticilik);
            lblYaraticilikDeger = new Label { Text = "%60", ForeColor = Color.Crimson, Location = new Point(190, y), AutoSize = true }; pnlAyarlar.Controls.Add(lblYaraticilikDeger);
            y += 30; pnlAyarlar.Controls.Add(new Label { Text = "Saydamlık:", ForeColor = Color.Silver, Location = new Point(12, y), AutoSize = true });
            y += 20; trkSaydamlik = new TrackBar { Location = new Point(10, y), Size = new Size(230, 45), Minimum = 20, Maximum = 100, Value = 100, TickStyle = TickStyle.None }; trkSaydamlik.Scroll += (s, e) => { this.Opacity = trkSaydamlik.Value / 100.0; }; pnlAyarlar.Controls.Add(trkSaydamlik);
            y += 30; chkUstteKal = new CheckBox { Text = "Üstte Kal", ForeColor = Color.Gray, Location = new Point(15, y), AutoSize = true }; chkUstteKal.CheckedChanged += (s, e) => { this.TopMost = chkUstteKal.Checked; }; pnlAyarlar.Controls.Add(chkUstteKal);
            y += 25; chkSesler = new CheckBox { Text = "Sesler", ForeColor = Color.Gray, Location = new Point(15, y), AutoSize = true, Checked = true }; chkSesler.CheckedChanged += (s, e) => { sesEfektiAcik = chkSesler.Checked; }; pnlAyarlar.Controls.Add(chkSesler);
            y += 30; pnlAyarlar.Controls.Add(new Label { Text = "Token (Uzunluk):", ForeColor = Color.Silver, Location = new Point(12, y), AutoSize = true });
            y += 20; nudToken = new NumericUpDown { Location = new Point(15, y), Size = new Size(230, 25), Minimum = 100, Maximum = 8000, Value = 1024, Increment = 100 }; nudToken.ValueChanged += (s, e) => { maxTokenSayisi = (int)nudToken.Value; }; pnlAyarlar.Controls.Add(nudToken);
        }

        private void SaatModuArayuzunuKur()
        {
            pnlSaatModu = new Panel(); pnlSaatModu.Dock = DockStyle.Fill; pnlSaatModu.BackColor = Color.Black; pnlSaatModu.Visible = false; this.Controls.Add(pnlSaatModu);
            lblDevSaat = new Label(); lblDevSaat.Dock = DockStyle.Fill; lblDevSaat.TextAlign = ContentAlignment.MiddleCenter; lblDevSaat.ForeColor = Color.White; lblDevSaat.Font = new Font("Impact", 120, FontStyle.Bold); lblDevSaat.Text = "00:00"; pnlSaatModu.Controls.Add(lblDevSaat);
            lblDevTarih = new Label(); lblDevTarih.Dock = DockStyle.Bottom; lblDevTarih.Height = 100; lblDevTarih.TextAlign = ContentAlignment.TopCenter; lblDevTarih.ForeColor = Color.Gray; lblDevTarih.Font = new Font("Segoe UI", 30); lblDevTarih.Text = "Tarih"; pnlSaatModu.Controls.Add(lblDevTarih);
            lblPilDurumu = new Label(); lblPilDurumu.AutoSize = true; lblPilDurumu.Location = new Point(20, 20); lblPilDurumu.ForeColor = Color.Lime; lblPilDurumu.Font = new Font("Consolas", 14); pnlSaatModu.Controls.Add(lblPilDurumu);
            tmrSaatModu = new System.Windows.Forms.Timer { Interval = 1000 };
            tmrSaatModu.Tick += (s, e) => { lblDevSaat.Text = DateTime.Now.ToString("HH:mm"); lblDevTarih.Text = DateTime.Now.ToString("d MMMM yyyy, dddd"); PowerStatus p = SystemInformation.PowerStatus; string pilIcon = p.PowerLineStatus == PowerLineStatus.Online ? "⚡" : "🔋"; lblPilDurumu.Text = $"{pilIcon} Pil: %{p.BatteryLifePercent * 100}"; };
        }

        private void PanicModuArayuzunuKur()
        {
            pnlPanicModu = new Panel(); pnlPanicModu.Dock = DockStyle.Fill; pnlPanicModu.BackColor = Color.FromArgb(0, 120, 215); pnlPanicModu.Visible = false; this.Controls.Add(pnlPanicModu);
            Label lblSpinner = new Label(); lblSpinner.Text = "((  ))"; lblSpinner.ForeColor = Color.White; lblSpinner.Font = new Font("Segoe UI", 30); lblSpinner.AutoSize = true; lblSpinner.Location = new Point(100, 200); pnlPanicModu.Controls.Add(lblSpinner);
            lblUpdateText = new Label(); lblUpdateText.Text = "Windows güncelleştirmeleri üzerinde çalışılıyor\nBilgisayarınızı kapatmayın"; lblUpdateText.ForeColor = Color.White; lblUpdateText.Font = new Font("Segoe UI Light", 20); lblUpdateText.AutoSize = true; lblUpdateText.Location = new Point(100, 280); pnlPanicModu.Controls.Add(lblUpdateText);
            lblYuzde = new Label(); lblYuzde.Text = "%27 tamamlandı"; lblYuzde.ForeColor = Color.White; lblYuzde.Font = new Font("Segoe UI Light", 20); lblYuzde.AutoSize = true; lblYuzde.Location = new Point(100, 380); pnlPanicModu.Controls.Add(lblYuzde);
            tmrPanicAnimasyon = new System.Windows.Forms.Timer { Interval = 4000 };
            tmrPanicAnimasyon.Tick += (s, e) => { Random rnd = new Random(); int mevcut = int.Parse(lblYuzde.Text.Split('%')[1].Split(' ')[0]); if (mevcut < 99) mevcut += rnd.Next(0, 3); lblYuzde.Text = $"%{mevcut} tamamlandı"; if (lblSpinner.Text == "((  ))") lblSpinner.Text = "( (  ) )"; else lblSpinner.Text = "((  ))"; };
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F12) PanicModuGecis(); 
            if (e.KeyCode == Keys.F5 && !panicModuAktif) SaatModuGecis(); 
            if (e.KeyCode == Keys.Escape) { if (panicModuAktif) PanicModuGecis(); else if (saatModuAktif) SaatModuGecis(); else if (tamEkranMi) TamEkranGecis(); }
            if (e.Control && e.KeyCode == Keys.P && !panicModuAktif) { pnlKomutPaleti.Visible = !pnlKomutPaleti.Visible; if (pnlKomutPaleti.Visible) { txtKomut.Clear(); txtKomut.Focus(); pnlKomutPaleti.Location = new Point((this.Width - 400) / 2, 100); } }
        }

        private void Form1_MouseWheel(object sender, MouseEventArgs e)
        {
            if (Control.ModifierKeys == Keys.Control) { if (e.Delta > 0 && fontBuyuklugu < 40) fontBuyuklugu += 1f; else if (e.Delta < 0 && fontBuyuklugu > 8) fontBuyuklugu -= 1f; txtGecmis.Font = new Font("Consolas", fontBuyuklugu); }
        }

        private void KomutPaletiniKur()
        {
            pnlKomutPaleti = new Panel { Size = new Size(400, 60), BackColor = Color.FromArgb(50, 50, 50), Visible = false }; pnlKomutPaleti.Location = new Point((this.Width - 400) / 2, 100); this.Controls.Add(pnlKomutPaleti); pnlKomutPaleti.BringToFront();
            Label l = new Label { Text = "Komut: (temizle, kaydet, panic, exit)", ForeColor = Color.Gray, Location = new Point(5, 5), AutoSize = true }; pnlKomutPaleti.Controls.Add(l);
            txtKomut = new TextBox { Location = new Point(10, 25), Size = new Size(380, 25), BackColor = Color.Black, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            txtKomut.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { CalistirKomut(txtKomut.Text); pnlKomutPaleti.Visible = false; e.SuppressKeyPress = true; } if (e.KeyCode == Keys.Escape) pnlKomutPaleti.Visible = false; };
            pnlKomutPaleti.Controls.Add(txtKomut);
        }

        private void CalistirKomut(string komut)
        {
            komut = komut.ToLower().Trim();
            if (komut == "temizle") { txtGecmis.Clear(); sohbetGecmisiListesi.Clear(); } else if (komut == "exit") Application.Exit(); else if (komut == "kaydet") HtmlOlarakKaydet(); else if (komut == "tema") TemaDegistir(); else if (komut == "panic") PanicModuGecis(); else MessageBox.Show("?");
        }

        private void TemaDegistir()
        {
            if (temaRengi == Color.Crimson) temaRengi = Color.DodgerBlue; else if (temaRengi == Color.DodgerBlue) temaRengi = Color.SeaGreen; else if (temaRengi == Color.SeaGreen) temaRengi = Color.DarkOrchid; else if (temaRengi == Color.DarkOrchid) temaRengi = Color.Gold; else temaRengi = Color.Crimson;
            btnGonder.BackColor = temaRengi; this.Icon = OzelIconYap(temaRengi); lblDevSaat.ForeColor = temaRengi; lblDurum.ForeColor = temaRengi; foreach (Control c in pnlUstMenu.Controls) if (c is Button && c != btnTamEkran) c.ForeColor = temaRengi;
        }

        private void HtmlOlarakKaydet()
        {
            SaveFileDialog sfd = new SaveFileDialog(); sfd.Filter = "HTML|*.html"; sfd.FileName = $"TdAI_{DateTime.Now:yyyyMMdd}.html";
            if (sfd.ShowDialog() == DialogResult.OK) { StringBuilder html = new StringBuilder(); html.Append($"<html><body style='background:#111; color:#ddd; font-family:Consolas; padding:20px;'><h1 style='color:{ColorTranslator.ToHtml(temaRengi)};'>Td AI V1.0 Kayıt</h1><hr/>"); foreach (string line in txtGecmis.Lines) html.Append($"<p>{line}</p>"); html.Append("</body></html>"); File.WriteAllText(sfd.FileName, html.ToString()); }
        }

        private void AnimasyonlariBaslat()
        {
            tmrAcilis = new System.Windows.Forms.Timer { Interval = 20 }; tmrAcilis.Tick += (s, e) => { this.Opacity += 0.05; if (this.Opacity >= 1) tmrAcilis.Stop(); }; tmrAcilis.Start();
            tmrYazim = new System.Windows.Forms.Timer { Interval = 10 }; tmrYazim.Tick += TmrYazim_Tick;
            tmrSistemBilgi = new System.Windows.Forms.Timer { Interval = 1000 }; tmrSistemBilgi.Tick += (s, e) => { long ram = Process.GetCurrentProcess().WorkingSet64 / 1024 / 1024; float cpu = 0; try { cpu = cpuSayaci.NextValue(); } catch {} lblSistemBilgi.Text = $"CPU: %{cpu:0} | RAM: {ram} MB | {DateTime.Now:HH:mm:ss}"; }; tmrSistemBilgi.Start();
        }

        private async void BtnGonder_Click(object sender, EventArgs e)
        {
            string soru = txtMesaj.Text.Trim(); if (string.IsNullOrEmpty(soru) || tmrYazim.Enabled) return;
            if (!NetworkInterface.GetIsNetworkAvailable()) { MessageBox.Show("İnternet Yok!"); return; }
            EkranaYaz("Sen", soru); SohbeteKaydet("Sen", soru); sohbetGecmisiListesi.Add(new { role = "user", content = soru });
            txtMesaj.Clear(); txtMesaj.Enabled = false; btnGonder.Text = "🧠"; SesCal("notify"); 
            try
            {
                string sistemTalimati = "Sen yardımsever bir asistansın."; string secilenMod = cmbKisilik.SelectedItem != null ? cmbKisilik.SelectedItem.ToString() : "Kıdemli Yazılımcı";
                if (secilenMod == "ÖZEL") sistemTalimati = txtOzelPrompt.Text; else if (secilenMod == "Kıdemli Yazılımcı") sistemTalimati = "Uzman yazılımcısın."; else if (secilenMod == "Eğlenceli Kanka") sistemTalimati = "Sokak ağzı konuş."; else if (secilenMod == "Hackerman") sistemTalimati = "Hacker gibi konuş."; else if (secilenMod == "Agresif") sistemTalimati = "Tersle.";
                if (!string.IsNullOrEmpty(yuklenenDosyaIcerigi)) sohbetGecmisiListesi[sohbetGecmisiListesi.Count - 1] = new { role = "user", content = $"DOSYA: {yuklenenDosyaIcerigi}\n\nSORU: {soru}" };
                string cevap = await GroqApiIstegi(sistemTalimati); sohbetGecmisiListesi.Add(new { role = "assistant", content = cevap });
                txtGecmis.AppendText("\n"); txtGecmis.SelectionColor = temaRengi; txtGecmis.SelectionFont = new Font("Consolas", fontBuyuklugu + 1, FontStyle.Bold); txtGecmis.AppendText("Td AI: "); txtGecmis.SelectionColor = Color.Gainsboro; txtGecmis.SelectionFont = new Font("Consolas", fontBuyuklugu); txtGecmis.AppendText("\n");
                hedeflenenYazi = cevap; yazimIndeksi = 0; tmrYazim.Start(); SohbeteKaydet("Td AI", cevap);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); txtMesaj.Enabled = true; }
        }

        private async Task<string> GroqApiIstegi(string sistemTalimati)
        {
            using (HttpClient client = new HttpClient()) { client.DefaultRequestHeaders.Add("Authorization", $"Bearer {ApiKey}"); var mesajListesi = new List<dynamic>(); mesajListesi.Add(new { role = "system", content = sistemTalimati }); int baslangic = Math.Max(0, sohbetGecmisiListesi.Count - 10); for (int i = baslangic; i < sohbetGecmisiListesi.Count; i++) mesajListesi.Add(sohbetGecmisiListesi[i]); var data = new { model = "llama-3.3-70b-versatile", messages = mesajListesi, temperature = yaraticilikSeviyesi, max_tokens = maxTokenSayisi }; var content = new StringContent(JsonSerializer.Serialize(data), Encoding.UTF8, "application/json"); var response = await client.PostAsync(ApiUrl, content); var resStr = await response.Content.ReadAsStringAsync(); using (JsonDocument doc = JsonDocument.Parse(resStr)) { if (doc.RootElement.TryGetProperty("choices", out var choices)) return choices[0].GetProperty("message").GetProperty("content").GetString(); return "Hata: " + resStr; } }
        }
        private void TmrYazim_Tick(object sender, EventArgs e) { if (yazimIndeksi < hedeflenenYazi.Length) { txtGecmis.AppendText(hedeflenenYazi[yazimIndeksi].ToString()); yazimIndeksi++; txtGecmis.SelectionStart = txtGecmis.Text.Length; txtGecmis.ScrollToCaret(); } else { tmrYazim.Stop(); txtGecmis.AppendText("\n\n"); txtMesaj.Enabled = true; btnGonder.Text = "GÖNDER"; txtMesaj.Focus(); SesCal("success"); } }
        private void BtnGecmisYukle_Click(object sender, EventArgs e) { OpenFileDialog ofd = new OpenFileDialog(); ofd.InitialDirectory = kayitKlasoru; ofd.Filter = "Sohbet|*.txt"; if (ofd.ShowDialog() == DialogResult.OK) { aktifDosyaYolu = ofd.FileName; txtGecmis.Text = File.ReadAllText(aktifDosyaYolu); sohbetGecmisiListesi.Clear(); pnlAyarlar.Visible = false; } }
        private void BtnDosyaYukle_Click(object sender, EventArgs e) { OpenFileDialog ofd = new OpenFileDialog(); if (ofd.ShowDialog() == DialogResult.OK) { yuklenenDosyaIcerigi = File.ReadAllText(ofd.FileName); lblDurum.Text = "Dosya OK"; SesCal("success"); } }
        private void TamEkranGecis() { if (!tamEkranMi) { this.FormBorderStyle = FormBorderStyle.None; this.WindowState = FormWindowState.Maximized; btnTamEkran.Text = "❌ ÇIK"; tamEkranMi = true; } else { this.FormBorderStyle = FormBorderStyle.Sizable; this.WindowState = FormWindowState.Normal; btnTamEkran.Text = "⛶"; tamEkranMi = false; } }
        private void EkranaYaz(string kim, string m) { txtGecmis.SelectionColor = Color.DarkGray; txtGecmis.AppendText($"{kim}: "); txtGecmis.SelectionColor = Color.White; txtGecmis.AppendText($"{m}\n\n"); txtGecmis.ScrollToCaret(); }
        private void SesCal(string tur) { if (!sesEfektiAcik) return; if (tur == "notify") SystemSounds.Asterisk.Play(); if (tur == "success") SystemSounds.Exclamation.Play(); }
        private Icon OzelIconYap(Color c) { Bitmap bmp = new Bitmap(64, 64); using (Graphics g = Graphics.FromImage(bmp)) { g.Clear(Color.Transparent); using (Font f = new Font("Impact", 40, FontStyle.Bold)) using (Brush b = new SolidBrush(c)) { g.DrawString("T", f, b, 5, 0); } } return Icon.FromHandle(bmp.GetHicon()); }
        private Button StilButon(string text, int x, int y, int w, Color renk) { Button btn = new Button(); btn.Text = text; btn.Location = new Point(x, y); btn.Size = new Size(w, 35); btn.BackColor = renk; btn.ForeColor = Color.White; btn.FlatStyle = FlatStyle.Flat; btn.FlatAppearance.BorderSize = 0; return btn; }
    }
}