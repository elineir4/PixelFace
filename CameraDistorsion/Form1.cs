using System;
using System.Drawing;
using System.Windows.Forms;
using OpenCvSharp;
using OpenCvSharp.Extensions;
using System.IO;

namespace CameraDistorsion
{
    public partial class Form1 : Form
    {
        private VideoCapture captura;
        private System.Windows.Forms.Timer timer;
        private CascadeClassifier faceCascade;

        // Se usa la estructura correcta de OpenCvSharp.Rect
        private OpenCvSharp.Rect ultimaCaraDetectada = new OpenCvSharp.Rect();

        public Form1()
        {
            InitializeComponent();

            this.BackColor = Color.FromArgb(5, 5, 5);  
            if (pictureBox1 != null)
            {
                pictureBox1.BackColor = Color.Black;
                pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
            }

            this.Load += Form1_Load;
            this.FormClosing += Form1_FormClosing;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            captura = new VideoCapture(0);

            if (!captura.IsOpened())
            {
                MessageBox.Show("No se encontró la cámara.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                faceCascade = new CascadeClassifier("haarcascade_frontalface_default.xml");
            }
            catch
            {
                // Si falta el archivo usará la posición central
            }

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 33; // ~30 FPS
            timer.Tick += ProcessFrame;
            timer.Start();
        }

        private void ProcessFrame(object sender, EventArgs e)
        {
            using (Mat frame = new Mat())
            {
                if (captura.Read(frame) && !frame.Empty())
                {
                    // Efecto espejo
                    Cv2.Flip(frame, frame, FlipMode.Y);

                    using (Mat gris = new Mat())
                    {
                        Cv2.CvtColor(frame, gris, ColorConversionCodes.BGR2GRAY);
                        Cv2.EqualizeHist(gris, gris);

                        OpenCvSharp.Rect targetRect = new OpenCvSharp.Rect();

                        // DETECCIÓN DINÁMICA DE CARA
                        OpenCvSharp.Rect[] rostros = new OpenCvSharp.Rect[0];
                        if (faceCascade != null && !faceCascade.Empty())
                        {
                            rostros = faceCascade.DetectMultiScale(
                                gris,
                                scaleFactor: 1.15,
                                minNeighbors: 5,
                                flags: HaarDetectionTypes.ScaleImage,
                                minSize: new OpenCvSharp.Size(80, 80)
                            );
                        }

                        if (rostros.Length > 0)
                        {
                            targetRect = rostros[0];
                            ultimaCaraDetectada = targetRect;
                        }
                        else if (ultimaCaraDetectada.Width > 0 && ultimaCaraDetectada.Height > 0)
                        {
                            targetRect = ultimaCaraDetectada;
                        }
                        else
                        {
                            int centroX = frame.Width / 2;
                            int centroY = frame.Height / 2;
                            targetRect = new OpenCvSharp.Rect(centroX - 90, centroY - 110, 180, 220);
                        }

                        // Limitar la posición al marco del video
                        targetRect.X = Math.Max(0, targetRect.X);
                        targetRect.Y = Math.Max(0, targetRect.Y);
                        targetRect.Width = Math.Min(targetRect.Width, frame.Width - targetRect.X);
                        targetRect.Height = Math.Min(targetRect.Height, frame.Height - targetRect.Y);

                        // PIXELADO SUAVE A LA CARA
                        if (targetRect.Width > 0 && targetRect.Height > 0)
                        {
                            using (Mat roi = new Mat(frame, targetRect))
                            using (Mat roiPequena = new Mat())
                            {
                                int resolucionPixel = 12;

                                Cv2.Resize(roi, roiPequena, new OpenCvSharp.Size(resolucionPixel, resolucionPixel), 0, 0, InterpolationFlags.Linear);
                                Cv2.Resize(roiPequena, roi, new OpenCvSharp.Size(targetRect.Width, targetRect.Height), 0, 0, InterpolationFlags.Nearest);
                            }

                            DibujarEsquinasRecuadro(frame, targetRect);
                        }
                    }

                    Bitmap image = BitmapConverter.ToBitmap(frame);
                    if (pictureBox1.Image != null)
                        pictureBox1.Image.Dispose();

                    pictureBox1.Image = image;
                }
            }
        }

        private void DibujarEsquinasRecuadro(Mat img, OpenCvSharp.Rect r)
        {
            int l = 10;
            Scalar colorEsquina = Scalar.White;
            int grosor = 1;

            // Esquina Superior Izquierda
            Cv2.Line(img, new OpenCvSharp.Point(r.X, r.Y), new OpenCvSharp.Point(r.X + l, r.Y), colorEsquina, grosor);
            Cv2.Line(img, new OpenCvSharp.Point(r.X, r.Y), new OpenCvSharp.Point(r.X, r.Y + l), colorEsquina, grosor);

            // Esquina Superior Derecha
            Cv2.Line(img, new OpenCvSharp.Point(r.X + r.Width, r.Y), new OpenCvSharp.Point(r.X + r.Width - l, r.Y), colorEsquina, grosor);
            Cv2.Line(img, new OpenCvSharp.Point(r.X + r.Width, r.Y), new OpenCvSharp.Point(r.X + r.Width, r.Y + l), colorEsquina, grosor);

            // Esquina Inferior Izquierda
            Cv2.Line(img, new OpenCvSharp.Point(r.X, r.Y + r.Height), new OpenCvSharp.Point(r.X + l, r.Y + r.Height), colorEsquina, grosor);
            Cv2.Line(img, new OpenCvSharp.Point(r.X, r.Y + r.Height), new OpenCvSharp.Point(r.X, r.Y + r.Height - l), colorEsquina, grosor);

            // Esquina Inferior Derecha
            Cv2.Line(img, new OpenCvSharp.Point(r.X + r.Width, r.Y + r.Height), new OpenCvSharp.Point(r.X + r.Width - l, r.Y + r.Height), colorEsquina, grosor);
            Cv2.Line(img, new OpenCvSharp.Point(r.X + r.Width, r.Y + r.Height), new OpenCvSharp.Point(r.X + r.Width, r.Y + r.Height - l), colorEsquina, grosor);
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            timer?.Stop();
            captura?.Release();
            faceCascade?.Dispose();
            Cv2.DestroyAllWindows();
        }
        private void pictureBox1_Click(object sender, EventArgs e)
        {
            // Requerido por el diseñador visual
        }

    }
}