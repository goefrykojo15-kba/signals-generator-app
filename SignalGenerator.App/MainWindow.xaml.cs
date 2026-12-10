using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SignalProcessing.Core;

namespace SignalGenerator.App
{
    public partial class MainWindow : Window
    {
        // Curves: the signals and their chart items (same order in both lists)
        private List<SingleChannelSignal> signals = new List<SingleChannelSignal>();
        private List<ScottPlot.IPlottable> signalPlots = new List<ScottPlot.IPlottable>();

        // Markers: out-of-range pieces and their chart items (lines)
        private List<RangeMark> marks = new List<RangeMark>();
        private List<ScottPlot.IPlottable> markPlots = new List<ScottPlot.IPlottable>();

        // Random number generator for white noise (create once, reuse)
        private Random random = new Random();

        public MainWindow()
        {
            InitializeComponent();
        }

        // ---------- Helpers ----------

        // Reads a number from a text box; "0.5" must use a dot
        private float ReadFloat(TextBox box)
        {
            return float.Parse(box.Text, CultureInfo.InvariantCulture);
        }

        // Adds a signal to the list and draws it
        private void AddSignal(SingleChannelSignal signal)
        {
            signals.Add(signal);
            signalPlots.Add(WpfPlot1.Plot.Add.Signal(signal.Data, signal.Period));
            WpfPlot1.Plot.Axes.AutoScale();
            WpfPlot1.Refresh();
        }

        // Removes everything: curves and markers
        private void ClearAll()
        {
            signals.Clear();
            signalPlots.Clear();
            marks.Clear();
            markPlots.Clear();
            WpfPlot1.Plot.Clear();
            WpfPlot1.Refresh();
        }

        // Clears the chart and shows only the given signal
        private void ShowOnly(SingleChannelSignal signal)
        {
            ClearAll();
            AddSignal(signal);
        }

        // Removes old marker lines and draws the current markers
        private void DrawMarks()
        {
            foreach (ScottPlot.IPlottable p in markPlots)
                WpfPlot1.Plot.Remove(p);
            markPlots.Clear();

            foreach (RangeMark m in marks)
            {
                var startLine = WpfPlot1.Plot.Add.VerticalLine(m.Start);
                startLine.Color = ScottPlot.Colors.Green;
                markPlots.Add(startLine);

                var endLine = WpfPlot1.Plot.Add.VerticalLine(m.End);
                endLine.Color = ScottPlot.Colors.Red;
                markPlots.Add(endLine);
            }

            WpfPlot1.Refresh();
        }

       

        // Window length from the text box, converted to samples; made odd
        private int GetWindowSamples(SingleChannelSignal signal)
        {
            float windowSec = ReadFloat(WindowBox);
            int w = (int)(windowSec * signal.Frequency + 0.5);
            if (w < 1) w = 1;
            if (w % 2 == 0) w++;      // offline filter needs an odd window
            return w;
        }

        // ---------- Generation ----------
        // Formulas: receive only numbers, never touch controls (static = no access to the window)

        private static float[] GenerateSine(float length, float freq, float period, float phase, float amplitude)
        {
            int n = (int)(length * freq + 0.5);
            float[] values = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / freq;
                values[i] = amplitude * (float)Math.Sin(2 * Math.PI * (t + phase) / period);
            }
            return values;
        }

        private static float[] GenerateLine(float length, float freq, float k, float b)
        {
            int n = (int)(length * freq + 0.5);
            float[] values = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / freq;
                values[i] = k * t + b;
            }
            return values;
        }

        private static float[] GenerateNoise(float length, float freq, float r, Random random)
        {
            int n = (int)(length * freq + 0.5);
            float[] values = new float[n];
            for (int i = 0; i < n; i++)
                values[i] = (float)(random.NextDouble() * 2 * r - r);   // [-R, R)
            return values;
        }

        // Button handlers: read the text boxes, call the formula, show the result

        private void SinButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                float length = ReadFloat(LengthBox);
                float freq = ReadFloat(FrequencyBox);
                float period = ReadFloat(PeriodBox);
                float phase = ReadFloat(PhaseBox);
                float amplitude = ReadFloat(AmplitudeBox);

                float[] values = GenerateSine(length, freq, period, phase, amplitude);
                AddSignal(new SingleChannelSignal(values, freq));
            }
            catch (FormatException)
            {
                MessageBox.Show("Check the numbers you entered (use a dot, e.g. 0.5)", "Error");
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        private void LineButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                float length = ReadFloat(LengthBox);
                float freq = ReadFloat(FrequencyBox);
                float k = ReadFloat(KBox);
                float b = ReadFloat(BBox);

                float[] values = GenerateLine(length, freq, k, b);
                AddSignal(new SingleChannelSignal(values, freq));
            }
            catch (FormatException)
            {
                MessageBox.Show("Check the numbers you entered (use a dot, e.g. 0.5)", "Error");
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        private void NoiseButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                float length = ReadFloat(LengthBox);
                float freq = ReadFloat(FrequencyBox);
                float r = ReadFloat(NoiseBox);

                float[] values = GenerateNoise(length, freq, r, random);
                AddSignal(new SingleChannelSignal(values, freq));
            }
            catch (FormatException)
            {
                MessageBox.Show("Check the numbers you entered (use a dot, e.g. 0.5)", "Error");
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }

        }

        // ---------- Operations on curves ----------

        private void SumButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShowOnly(SignalOperations.Sum(signals));
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        private void ConcatButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ShowOnly(SignalOperations.Concat(signals));
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }
        private void ResampleButton_Click(object sender, RoutedEventArgs e)
        {
            if (signals.Count == 0)
            {
                MessageBox.Show("No curve to resample", "Error");
                return;
            }

            try
            {
                float newFrequency = ReadFloat(NewFrequencyBox);
                int last = signals.Count - 1;

                // Calculate first: if it throws, the old curve stays on the chart
                SingleChannelSignal resampled = Resampler.Resample(signals[last], newFrequency);

                // Replace the last curve with the resampled one
                WpfPlot1.Plot.Remove(signalPlots[last]);
                signalPlots.RemoveAt(last);
                signals.RemoveAt(last);
                AddSignal(resampled);
            }
            catch (FormatException)
            {
                MessageBox.Show("Check the new frequency (use a dot, e.g. 0.5)", "Error");
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Error");
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (signals.Count == 0)
                return;

            int last = signals.Count - 1;

            // Remove exactly the chart item that belongs to the last curve
            WpfPlot1.Plot.Remove(signalPlots[last]);
            signalPlots.RemoveAt(last);
            signals.RemoveAt(last);

            WpfPlot1.Plot.Axes.AutoScale();
            WpfPlot1.Refresh();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            ClearAll();
        }

        // ---------- Filters ----------

        private void OfflineFilterButton_Click(object sender, RoutedEventArgs e)
        {
            if (signals.Count == 0)
            {
                MessageBox.Show("Нет кривой для фильтрации", "Ошибка");
                return;
            }

            try
            {
                SingleChannelSignal last = signals[signals.Count - 1];
                int w = GetWindowSamples(last);

                float[] filtered = OfflineFilter.Filter(last.Data, w);
                AddSignal(new SingleChannelSignal(filtered, last.Frequency));
            }
            catch (FormatException)
            {
                MessageBox.Show("Проверьте размер окна (дробные — через точку)", "Ошибка");
            }
        }

        private void OnlineFilterButton_Click(object sender, RoutedEventArgs e)
        {
            if (signals.Count == 0)
            {
                MessageBox.Show("Нет кривой для фильтрации", "Ошибка");
                return;
            }

            try
            {
                SingleChannelSignal last = signals[signals.Count - 1];
                int w = GetWindowSamples(last);

                OnlineFilter filter = new OnlineFilter(w);
                List<float> output = new List<float>();
                const int chunkSize = 7;

                // Feed the signal to the filter in pieces of 7 samples,
                // as if the data were arriving live
                for (int start = 0; start < last.Count; start += chunkSize)
                {
                    float[] chunk = last.Data.Skip(start).Take(chunkSize).ToArray();
                    output.AddRange(filter.Filter(chunk));
                }

                AddSignal(new SingleChannelSignal(output.ToArray(), last.Frequency));
            }
            catch (FormatException)
            {
                MessageBox.Show("Проверьте размер окна (дробные — через точку)", "Ошибка");
            }
        }

        // ---------- Out-of-range detection ----------

        private void RangeButton_Click(object sender, RoutedEventArgs e)
        {
            if (signals.Count == 0)
            {
                MessageBox.Show("Нет кривой для анализа", "Ошибка");
                return;
            }

            try
            {
                float min = ReadFloat(MinBox);
                float max = ReadFloat(MaxBox);
                float duration = ReadFloat(DurationBox);

                if (min >= max)
                {
                    MessageBox.Show("Мин. должен быть меньше Макс.", "Ошибка");
                    return;
                }

                SingleChannelSignal last = signals[signals.Count - 1];
                int minLength = (int)(duration * last.Frequency + 0.5);

                SingleChannelRangeAnalyzer analyzer = new SingleChannelRangeAnalyzer(min, max, minLength);

                // Subscribe to the event: every time the analyzer finds a piece,
                // convert sample numbers to seconds and remember the marker
                marks.Clear();
                analyzer.OutOfRange += (s, args) =>
                {
                    marks.Add(new RangeMark(args.StartIndex * last.Period,
                                            args.EndIndex * last.Period));
                };

                analyzer.Analyze(last.Data);
                DrawMarks();

                // Show the allowed range as gray horizontal lines
                var minLine = WpfPlot1.Plot.Add.HorizontalLine(min);
                minLine.Color = ScottPlot.Colors.Gray;
                markPlots.Add(minLine);

                var maxLine = WpfPlot1.Plot.Add.HorizontalLine(max);
                maxLine.Color = ScottPlot.Colors.Gray;
                markPlots.Add(maxLine);

                WpfPlot1.Refresh();

                MessageBox.Show("Найдено выходов за диапазон: " + marks.Count, "Зашкалы");
            }
            catch (FormatException)
            {
                MessageBox.Show("Проверьте введённые числа (дробные — через точку, например 0.5)", "Ошибка");
            }
        }

        private void SaveMarksButton_Click(object sender, RoutedEventArgs e)
        {
            if (marks.Count == 0)
            {
                MessageBox.Show("Нет разметки для сохранения", "Ошибка");
                return;
            }

            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "csv-файл (*.csv)|*.csv";
            dialog.FileName = "MyMarkup";
            dialog.DefaultExt = "csv";

            if (dialog.ShowDialog() == true)
                RangeMarkupFile.Write(marks, dialog.FileName);
        }

        private void LoadMarksButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "csv-файл (*.csv)|*.csv";
            dialog.CheckFileExists = true;
            dialog.Multiselect = false;

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    marks = RangeMarkupFile.Read(dialog.FileName);
                    DrawMarks();
                }
                catch (FormatException ex)
                {
                    MessageBox.Show("Ошибка в файле: " + ex.Message, "Ошибка");
                }
                catch (IOException ex)
                {
                    MessageBox.Show("Не удалось прочитать файл: " + ex.Message, "Ошибка");
                }
            }
        }

        // ---------- Signal files ----------

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (signals.Count == 0)
            {
                MessageBox.Show("Нет сигнала для сохранения", "Ошибка");
                return;
            }

            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "csv-файл (*.csv)|*.csv";
            saveFileDialog.FileName = "MySignal";
            saveFileDialog.DefaultExt = "csv";

            if (saveFileDialog.ShowDialog() == true)
            {
                // Save the last added signal
                SingleChannelSignal last = signals[signals.Count - 1];
                SingleChannelSignalWriter.Write(last, saveFileDialog.FileName);
            }
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog myDialog = new OpenFileDialog();
            myDialog.Filter = "csv-файл (*.csv)|*.csv";
            myDialog.CheckFileExists = true;
            myDialog.Multiselect = false;

            if (myDialog.ShowDialog() == true)
            {
                try
                {
                    SingleChannelSignal signal = SingleChannelSignalReader.Read(myDialog.FileName);
                    AddSignal(signal);
                }
                catch (InvalidDataException ex)
                {
                    MessageBox.Show("Error in file: " + ex.Message, "Error");
                }
                catch (IOException ex)
                {
                    MessageBox.Show("Не удалось прочитать файл: " + ex.Message, "Ошибка");
                }
            }
        }
    }
}