using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace MLMathImageProcessor
{
    public partial class Form1 : Form
    {
        private Bitmap originalImage;
        private Bitmap processedImage;

        public Form1()
        {
            InitializeComponent();
            InitializeCustomComponents();
        }

        private void InitializeCustomComponents()
        {
            // ComboBox için işlemleri doldur
            comboBoxOperations.Items.AddRange(new string[] {
                "Grayscale",
                "Edge Detection",
                "Gaussian Blur",
                "Threshold",
                "Add Constant",
                "Subtract Constant",
                "Multiply Constant",
                "Divide Constant"
            });
            comboBoxOperations.SelectedIndex = 0;

            // TrackBar için başlangıç değerini ayarla
            UpdateThresholdLabel();
        }

        // Threshold label'ı güncelleme
        private void UpdateThresholdLabel()
        {
            labelThresholdValue.Text = $"Threshold: {trackBarThreshold.Value}";
        }

        // 1. RESİM YÜKLEME FONKSİYONU
        private void LoadImageButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif";
                openFileDialog.Title = "Select an Image File";

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        originalImage = new Bitmap(openFileDialog.FileName);
                        pictureBoxOriginal.Image = originalImage;
                        processedImage = null;
                        pictureBoxProcessed.Image = null;

                        statusLabel.Text = "Image loaded successfully: " + Path.GetFileName(openFileDialog.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error loading image: {ex.Message}", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // 2. GÖRÜNTÜ İŞLEME FONKSİYONU
        private void ProcessImageButton_Click(object sender, EventArgs e)
        {
            if (originalImage == null)
            {
                MessageBox.Show("Please load an image first!", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedOperation = comboBoxOperations.SelectedItem.ToString();

            try
            {
                switch (selectedOperation)
                {
                    case "Grayscale":
                        processedImage = ApplyGrayscale(originalImage);
                        break;
                    case "Edge Detection":
                        processedImage = ApplyEdgeDetection(originalImage);
                        break;
                    case "Gaussian Blur":
                        processedImage = ApplyGaussianBlur(originalImage);
                        break;
                    case "Threshold":
                        processedImage = ApplyThreshold(originalImage, trackBarThreshold.Value);
                        break;
                    case "Add Constant":
                        processedImage = ApplyMathOperation(originalImage, "add", (double)numericUpDownConstant.Value);
                        break;
                    case "Subtract Constant":
                        processedImage = ApplyMathOperation(originalImage, "subtract", (double)numericUpDownConstant.Value);
                        break;
                    case "Multiply Constant":
                        processedImage = ApplyMathOperation(originalImage, "multiply", (double)numericUpDownConstant.Value);
                        break;
                    case "Divide Constant":
                        if ((double)numericUpDownConstant.Value == 0)
                        {
                            MessageBox.Show("Cannot divide by zero!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                        processedImage = ApplyMathOperation(originalImage, "divide", (double)numericUpDownConstant.Value);
                        break;
                }

                pictureBoxProcessed.Image = processedImage;
                statusLabel.Text = $"Applied {selectedOperation} operation";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing image: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // 3. GRAYSCALE DÖNÜŞÜMÜ
        private Bitmap ApplyGrayscale(Bitmap image)
        {
            Bitmap result = new Bitmap(image.Width, image.Height);

            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    Color pixel = image.GetPixel(x, y);
                    int grayValue = (int)(pixel.R * 0.299 + pixel.G * 0.587 + pixel.B * 0.114);
                    Color grayColor = Color.FromArgb(grayValue, grayValue, grayValue);
                    result.SetPixel(x, y, grayColor);
                }
            }

            return result;
        }

        // 4. KENAR ALGILAMA (SOBEL FİLTRESİ)
        private Bitmap ApplyEdgeDetection(Bitmap image)
        {
            Bitmap grayscale = ApplyGrayscale(image);
            Bitmap result = new Bitmap(image.Width, image.Height);

            int[,] sobelX = { { -1, 0, 1 }, { -2, 0, 2 }, { -1, 0, 1 } };
            int[,] sobelY = { { 1, 2, 1 }, { 0, 0, 0 }, { -1, -2, -1 } };

            for (int y = 1; y < image.Height - 1; y++)
            {
                for (int x = 1; x < image.Width - 1; x++)
                {
                    int pixelX = 0;
                    int pixelY = 0;

                    for (int ky = -1; ky <= 1; ky++)
                    {
                        for (int kx = -1; kx <= 1; kx++)
                        {
                            Color pixel = grayscale.GetPixel(x + kx, y + ky);
                            int gray = pixel.R;

                            pixelX += gray * sobelX[ky + 1, kx + 1];
                            pixelY += gray * sobelY[ky + 1, kx + 1];
                        }
                    }

                    int magnitude = (int)Math.Sqrt(pixelX * pixelX + pixelY * pixelY);
                    magnitude = Math.Min(255, Math.Max(0, magnitude));

                    result.SetPixel(x, y, Color.FromArgb(magnitude, magnitude, magnitude));
                }
            }

            // Kenarları doldur
            for (int y = 0; y < image.Height; y++)
            {
                result.SetPixel(0, y, Color.Black);
                result.SetPixel(image.Width - 1, y, Color.Black);
            }
            for (int x = 0; x < image.Width; x++)
            {
                result.SetPixel(x, 0, Color.Black);
                result.SetPixel(x, image.Height - 1, Color.Black);
            }

            return result;
        }

        // 5. GAUSSIAN BLUR
        private Bitmap ApplyGaussianBlur(Bitmap image)
        {
            Bitmap result = new Bitmap(image.Width, image.Height);
            double[,] kernel = {
                {1, 2, 1},
                {2, 4, 2},
                {1, 2, 1}
            };
            double kernelSum = 16.0;

            for (int y = 1; y < image.Height - 1; y++)
            {
                for (int x = 1; x < image.Width - 1; x++)
                {
                    double r = 0, g = 0, b = 0;

                    for (int ky = -1; ky <= 1; ky++)
                    {
                        for (int kx = -1; kx <= 1; kx++)
                        {
                            Color pixel = image.GetPixel(x + kx, y + ky);
                            double weight = kernel[ky + 1, kx + 1] / kernelSum;

                            r += pixel.R * weight;
                            g += pixel.G * weight;
                            b += pixel.B * weight;
                        }
                    }

                    result.SetPixel(x, y, Color.FromArgb(
                        (int)Math.Min(255, Math.Max(0, r)),
                        (int)Math.Min(255, Math.Max(0, g)),
                        (int)Math.Min(255, Math.Max(0, b))
                    ));
                }
            }

            // Kenarları kopyala
            for (int y = 0; y < image.Height; y++)
            {
                result.SetPixel(0, y, image.GetPixel(0, y));
                result.SetPixel(image.Width - 1, y, image.GetPixel(image.Width - 1, y));
            }
            for (int x = 0; x < image.Width; x++)
            {
                result.SetPixel(x, 0, image.GetPixel(x, 0));
                result.SetPixel(x, image.Height - 1, image.GetPixel(x, image.Height - 1));
            }

            return result;
        }

        // 6. EŞİKLEME (THRESHOLD)
        private Bitmap ApplyThreshold(Bitmap image, int threshold)
        {
            Bitmap grayscale = ApplyGrayscale(image);
            Bitmap result = new Bitmap(image.Width, image.Height);

            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    Color pixel = grayscale.GetPixel(x, y);
                    int value = pixel.R > threshold ? 255 : 0;
                    result.SetPixel(x, y, Color.FromArgb(value, value, value));
                }
            }

            return result;
        }

        // 7. MATEMATİKSEL İŞLEMLER
        private Bitmap ApplyMathOperation(Bitmap image, string operation, double constant)
        {
            Bitmap result = new Bitmap(image.Width, image.Height);

            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    Color pixel = image.GetPixel(x, y);
                    int r = pixel.R, g = pixel.G, b = pixel.B;

                    switch (operation.ToLower())
                    {
                        case "add":
                            r = Clamp(pixel.R + (int)constant);
                            g = Clamp(pixel.G + (int)constant);
                            b = Clamp(pixel.B + (int)constant);
                            break;
                        case "subtract":
                            r = Clamp(pixel.R - (int)constant);
                            g = Clamp(pixel.G - (int)constant);
                            b = Clamp(pixel.B - (int)constant);
                            break;
                        case "multiply":
                            r = Clamp((int)(pixel.R * constant));
                            g = Clamp((int)(pixel.G * constant));
                            b = Clamp((int)(pixel.B * constant));
                            break;
                        case "divide":
                            r = Clamp((int)(pixel.R / constant));
                            g = Clamp((int)(pixel.G / constant));
                            b = Clamp((int)(pixel.B / constant));
                            break;
                    }

                    result.SetPixel(x, y, Color.FromArgb(r, g, b));
                }
            }

            return result;
        }

        private int Clamp(int value)
        {
            return Math.Min(255, Math.Max(0, value));
        }

        // 8. RESET FONKSİYONU
        private void ResetButton_Click(object sender, EventArgs e)
        {
            pictureBoxProcessed.Image = null;
            processedImage = null;
            trackBarThreshold.Value = 128;
            UpdateThresholdLabel();
            statusLabel.Text = "Processed image reset";
        }

        // 9. KAYDETME FONKSİYONU
        private void SaveImageButton_Click(object sender, EventArgs e)
        {
            if (processedImage == null)
            {
                MessageBox.Show("No processed image to save!", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "JPEG Image|*.jpg|PNG Image|*.png|Bitmap Image|*.bmp";
                saveFileDialog.Title = "Save Processed Image";

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        // Dosya uzantısına göre format belirle
                        ImageFormat format = ImageFormat.Jpeg;
                        string extension = Path.GetExtension(saveFileDialog.FileName).ToLower();

                        if (extension == ".png")
                            format = ImageFormat.Png;
                        else if (extension == ".bmp")
                            format = ImageFormat.Bmp;

                        processedImage.Save(saveFileDialog.FileName, format);
                        statusLabel.Text = "Image saved: " + Path.GetFileName(saveFileDialog.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error saving image: {ex.Message}", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // 10. MENÜ İŞLEMLERİ
        private void OpenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            LoadImageButton_Click(sender, e);
        }

        private void SaveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveImageButton_Click(sender, e);
        }

        private void ExitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void AboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show("ML Math Image Processor v1.0\n\n" +
                "This application demonstrates basic image processing and mathematical operations.\n" +
                "Created for ML Math Image Processing project.\n\n" +
                "Operations included:\n" +
                "- Grayscale conversion\n" +
                "- Edge detection (Sobel filter)\n" +
                "- Gaussian blur (3x3 kernel)\n" +
                "- Thresholding\n" +
                "- Mathematical operations (add, subtract, multiply, divide)",
                "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // TRACKBAR SCROLL EVENT - BU METOD EKSİKTİ!
        private void trackBarThreshold_Scroll(object sender, EventArgs e)
        {
            UpdateThresholdLabel();
        }

        // Menü item'ları için işlem seçimi
        private void grayscaleToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Grayscale";
            ProcessImageButton_Click(sender, e);
        }

        private void edgeDetectionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Edge Detection";
            ProcessImageButton_Click(sender, e);
        }

        private void blurToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Gaussian Blur";
            ProcessImageButton_Click(sender, e);
        }

        private void thresholdToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Threshold";
            ProcessImageButton_Click(sender, e);
        }

        private void addToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Add Constant";
            ProcessImageButton_Click(sender, e);
        }

        private void subtractToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Subtract Constant";
            ProcessImageButton_Click(sender, e);
        }

        private void multiplyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Multiply Constant";
            ProcessImageButton_Click(sender, e);
        }

        private void divideToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comboBoxOperations.SelectedItem = "Divide Constant";
            ProcessImageButton_Click(sender, e);
        }

        // Apply Math butonu için event handler
        private void buttonApplyMath_Click(object sender, EventArgs e)
        {
            ProcessImageButton_Click(sender, e);
        }
    }
}