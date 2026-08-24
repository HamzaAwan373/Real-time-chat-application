using ChatClient.WPF.Common;
using Newtonsoft.Json;
using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace ChatClient.WPF
{
    public partial class AddContactWindow : Window
    {
        private TcpClient client;
        private int userId;

        public AddContactWindow(TcpClient c, int Id)
        {
            InitializeComponent();
            client = c;
            userId = Id;
        }

        private async void AddButton_Click(object sender, RoutedEventArgs e)
        {
            string phone = PhoneTextBox.Text.Trim();
            if (string.IsNullOrEmpty(phone))
            {
                StatusTextBlock.Text = "Please enter a phone number.";
                StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                return;
            }

            AddButton.IsEnabled = false;
            SendAddContactRequest(PhoneTextBox.Text);
        }

        public void SendAddContactRequest(string phone)
        {
            try
            {
                var req = new Request<object>
                {
                    Type = "add_contact",
                    Data = new
                    {
                        UserId = userId,
                        PhoneNumber = phone
                    }
                };

                string json = JsonConvert.SerializeObject(req);
                byte[] data = Encoding.UTF8.GetBytes(json);

                NetworkStream stream = client.GetStream();
                stream.Write(data, 0, data.Length);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            finally
            {
                AddButton.IsEnabled = true;
            }
        }
    }
}