using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using LogisticShop.Shared.Models;

namespace LogisticShop.Client
{
    public partial class MainWindow : Window
    {
        private string _serverAddress = "127.0.0.1";
        private int _serverPort = 8888;
        private string _username;

        public MainWindow()
        {
            InitializeComponent();
        }

        public MainWindow(string username)
        {
            InitializeComponent();
            _username = username;
            lblStatus.Text = $"Добро пожаловать, {username}!";
            LoadParcels();

            btnAdd.Click += BtnAdd_Click;
            btnUpdate.Click += BtnUpdate_Click;
            btnDelete.Click += BtnDelete_Click;
            btnRefresh.Click += BtnRefresh_Click;
            btnSearch.Click += BtnSearch_Click;
            dgParcels.SelectionChanged += DgParcels_SelectionChanged;
        }

        private string SendCommand(string command, string data = "")
        {
            try
            {
                using var client = new TcpClient();
                client.Connect(_serverAddress, _serverPort);
                using var stream = client.GetStream();

                string message = string.IsNullOrEmpty(data) ? command : command + "|" + data;
                byte[] bytes = Encoding.UTF8.GetBytes(message);
                stream.Write(bytes, 0, bytes.Length);

                byte[] buffer = new byte[8192];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                return Encoding.UTF8.GetString(buffer, 0, bytesRead);
            }
            catch (Exception ex)
            {
                return $"ERROR|{ex.Message}";
            }
        }

        private void LoadParcels()
        {
            string response = SendCommand("GET_ALL");
            if (response.StartsWith("DATA|"))
            {
                string json = response.Substring(5);
                var parcels = JsonSerializer.Deserialize<List<Parcel>>(json);
                dgParcels.ItemsSource = parcels;
                lblStatus.Text = $"Загружено посылок: {parcels?.Count ?? 0}";
            }
            else
            {
                MessageBox.Show("Ошибка загрузки", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadParcels();
            txtSearch.Text = "";
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm()) return;

            var parcel = new Parcel
            {
                TrackingNumber = txtTrackingNumber.Text,
                SenderName = txtSenderName.Text,
                ReceiverName = txtReceiverName.Text,
                CityFrom = txtCityFrom.Text,
                CityTo = txtCityTo.Text,
                Weight = double.Parse(txtWeight.Text),
                Description = txtDescription.Text,
                Status = (cboStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Ожидает отправки",
                CreatedDate = DateTime.Now
            };

            string jsonData = JsonSerializer.Serialize(parcel);
            string response = SendCommand("ADD_ORM", jsonData);

            if (response.StartsWith("SUCCESS"))
            {
                MessageBox.Show("Посылка добавлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadParcels();
                ClearForm();
            }
            else
            {
                MessageBox.Show("Ошибка добавления", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (dgParcels.SelectedItem is not Parcel selected)
            {
                MessageBox.Show("Выберите посылку", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateForm()) return;

            selected.TrackingNumber = txtTrackingNumber.Text;
            selected.SenderName = txtSenderName.Text;
            selected.ReceiverName = txtReceiverName.Text;
            selected.CityFrom = txtCityFrom.Text;
            selected.CityTo = txtCityTo.Text;
            selected.Weight = double.Parse(txtWeight.Text);
            selected.Description = txtDescription.Text;
            selected.Status = (cboStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Ожидает отправки";

            string jsonData = JsonSerializer.Serialize(selected);
            string response = SendCommand("UPDATE_ORM", jsonData);

            if (response.StartsWith("SUCCESS"))
            {
                MessageBox.Show("Посылка обновлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadParcels();
                ClearForm();
            }
            else
            {
                MessageBox.Show("Ошибка обновления", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgParcels.SelectedItem is not Parcel selected)
            {
                MessageBox.Show("Выберите посылку", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить посылку № {selected.TrackingNumber}?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            string response = SendCommand("DELETE_ORM", selected.Id.ToString());

            if (response.StartsWith("SUCCESS"))
            {
                MessageBox.Show("Посылка удалена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadParcels();
                ClearForm();
            }
            else
            {
                MessageBox.Show("Ошибка удаления", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                LoadParcels();
                return;
            }

            string response = SendCommand("SEARCH_ORM", txtSearch.Text);
            if (response.StartsWith("DATA|"))
            {
                string json = response.Substring(5);
                var results = JsonSerializer.Deserialize<List<Parcel>>(json);
                dgParcels.ItemsSource = results;
                lblStatus.Text = $"Найдено: {results?.Count ?? 0}";
            }
            else
            {
                MessageBox.Show("Ошибка поиска", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DgParcels_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (dgParcels.SelectedItem is Parcel selected)
            {
                txtTrackingNumber.Text = selected.TrackingNumber;
                txtSenderName.Text = selected.SenderName;
                txtReceiverName.Text = selected.ReceiverName;
                txtCityFrom.Text = selected.CityFrom;
                txtCityTo.Text = selected.CityTo;
                txtWeight.Text = selected.Weight.ToString();
                txtDescription.Text = selected.Description;
                for (int i = 0; i < cboStatus.Items.Count; i++)
                {
                    if ((cboStatus.Items[i] as ComboBoxItem)?.Content.ToString() == selected.Status)
                    {
                        cboStatus.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(txtTrackingNumber.Text))
            {
                MessageBox.Show("Введите номер отправления", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (string.IsNullOrWhiteSpace(txtSenderName.Text))
            {
                MessageBox.Show("Введите отправителя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (string.IsNullOrWhiteSpace(txtReceiverName.Text))
            {
                MessageBox.Show("Введите получателя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (!double.TryParse(txtWeight.Text, out _))
            {
                MessageBox.Show("Введите вес", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void ClearForm()
        {
            txtTrackingNumber.Text = "";
            txtSenderName.Text = "";
            txtReceiverName.Text = "";
            txtCityFrom.Text = "";
            txtCityTo.Text = "";
            txtWeight.Text = "";
            txtDescription.Text = "";
            cboStatus.SelectedIndex = -1;
        }
    }
}