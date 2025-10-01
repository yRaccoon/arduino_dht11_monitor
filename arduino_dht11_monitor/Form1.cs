using System;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace arduino_dht11_monitor
{
    public partial class Form1 : Form
    {
        private SerialPort serialPort;
        private Timer dataTimer;
        private int dataPointCount = 0;
        private const int MaxDataPoints = 50;

        public Form1()
        {
            InitializeComponent();
            InitializeSerialPort();
            InitializeChart();
            InitializeTimer();
        }

        private void InitializeSerialPort()
        {
            serialPort = new SerialPort();
            serialPort.BaudRate = 9600;
            serialPort.DataReceived += SerialPort_DataReceived;

            // Populate COM ports
            string[] ports = SerialPort.GetPortNames();
            cmbComPort.Items.AddRange(ports);
            if (ports.Length > 0)
                cmbComPort.SelectedIndex = 0;
        }

        private void InitializeChart()
        {
            // Configure chart
            chart1.Series.Clear();

            // Temperature series
            Series tempSeries = new Series("Temperature");
            tempSeries.ChartType = SeriesChartType.Line;
            tempSeries.Color = Color.Red;
            tempSeries.BorderWidth = 2;
            chart1.Series.Add(tempSeries);

            // Humidity series
            Series humSeries = new Series("Humidity");
            humSeries.ChartType = SeriesChartType.Line;
            humSeries.Color = Color.Blue;
            humSeries.BorderWidth = 2;
            chart1.Series.Add(humSeries);

            // Configure chart area
            chart1.ChartAreas[0].AxisX.Title = "Time";
            chart1.ChartAreas[0].AxisY.Title = "Value";
            chart1.ChartAreas[0].AxisY.Minimum = 0;
            chart1.ChartAreas[0].AxisY.Maximum = 100;

            chart1.Legends[0].Enabled = true;
        }

        private void InitializeTimer()
        {
            dataTimer = new Timer();
            dataTimer.Interval = 1000;
            dataTimer.Tick += DataTimer_Tick;
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string data = serialPort.ReadLine();
                this.Invoke(new Action(() => ProcessData(data)));
            }
            catch (Exception ex)
            {
                this.Invoke(new Action(() =>
                    AddToLog($"Error reading data: {ex.Message}")));
            }
        }

        private void ProcessData(string data)
        {
            try
            {
                if (data.Contains("TEMP:") && data.Contains("HUM:"))
                {
                    string[] parts = data.Split(',');

                    if (parts.Length == 2)
                    {
                        // Extract temperature
                        string tempStr = parts[0].Replace("TEMP:", "").Trim();
                        float temperature = float.Parse(tempStr);

                        // Extract humidity
                        string humStr = parts[1].Replace("HUM:", "").Trim();
                        float humidity = float.Parse(humStr);

                        // Update UI
                        UpdateSensorData(temperature, humidity);
                        UpdateChart(temperature, humidity);

                        AddToLog($"Temp: {temperature:F1}°C, Hum: {humidity:F1}%");
                    }
                }
            }
            catch (Exception ex)
            {
                AddToLog($"Error processing data: {ex.Message}");
            }
        }

        private void UpdateSensorData(float temperature, float humidity)
        {
            lblTemperature.Text = $"{temperature:F1}°C";
            lblHumidity.Text = $"{humidity:F1}%";

            // Update status based on values
            if (temperature > 30)
                lblTemperature.ForeColor = Color.Red;
            else if (temperature < 15)
                lblTemperature.ForeColor = Color.Blue;
            else
                lblTemperature.ForeColor = Color.Green;

            if (humidity > 80)
                lblHumidity.ForeColor = Color.Red;
            else if (humidity < 30)
                lblHumidity.ForeColor = Color.Orange;
            else
                lblHumidity.ForeColor = Color.Green;
        }

        private void UpdateChart(float temperature, float humidity)
        {
            dataPointCount++;

            // Add data points
            chart1.Series["Temperature"].Points.AddXY(dataPointCount, temperature);
            chart1.Series["Humidity"].Points.AddXY(dataPointCount, humidity);

            // Limit number of data points
            if (chart1.Series["Temperature"].Points.Count > MaxDataPoints)
            {
                chart1.Series["Temperature"].Points.RemoveAt(0);
                chart1.Series["Humidity"].Points.RemoveAt(0);
            }

            // Refresh chart
            chart1.Invalidate();
        }

        private void AddToLog(string message)
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            txtLog.AppendText($"[{timestamp}] {message}\r\n");
            txtLog.ScrollToCaret();
        }

        private void DataTimer_Tick(object sender, EventArgs e)
        {
            // Optional: You can use this for periodic tasks
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                if (serialPort.IsOpen)
                {
                    serialPort.Close();
                    btnConnect.Text = "Connect";
                    AddToLog("Disconnected from Arduino");
                }
                else
                {
                    if (cmbComPort.SelectedItem == null)
                    {
                        MessageBox.Show("Please select a COM port", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    serialPort.PortName = cmbComPort.SelectedItem.ToString();
                    serialPort.Open();
                    btnConnect.Text = "Disconnect";
                    AddToLog($"Connected to {serialPort.PortName}");

                    // Clear previous data
                    dataPointCount = 0;
                    chart1.Series["Temperature"].Points.Clear();
                    chart1.Series["Humidity"].Points.Clear();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Connection Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            txtLog.Clear();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (serialPort.IsOpen)
                serialPort.Close();

            dataTimer?.Stop();
            dataTimer?.Dispose();
        }

    }
}