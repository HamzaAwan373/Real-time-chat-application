using ChatClient.WPF.Common;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ChatClient.WPF
{

    public partial class SignupWindow : Window
    {
        TcpClient client;
        public SignupWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => PhoneTextBox.Focus();
        }

        private async void SignupButton_Click(object sender, RoutedEventArgs e)
        {
            string phone = PhoneTextBox.Text.Trim();
            string username = UsernameTextBox.Text.Trim();
            string password = PasswordBox.Password;
            string confirm = ConfirmPasswordBox.Password;

            if (string.IsNullOrEmpty(phone) || string.IsNullOrEmpty(username) ||
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirm))
            {
                StatusTextBlock.Text = "All fields are required.";
                StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                return;
            }

            if (password != confirm)
            {
                StatusTextBlock.Text = "Passwords do not match.";
                StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                return;
            }

            SignupButton.IsEnabled = false;
            PhoneTextBox.IsEnabled = false;
            UsernameTextBox.IsEnabled = false;
            PasswordBox.IsEnabled = false;
            ConfirmPasswordBox.IsEnabled = false;
            StatusTextBlock.Text = "Signing up...";
            StatusTextBlock.Foreground = System.Windows.Media.Brushes.Gray;

            try
            {
                bool success = await SignupUserAsync(phone, username, password);
                if (success)
                {
                    StatusTextBlock.Text = "Sign up successful! You can now login.";
                    StatusTextBlock.Foreground = System.Windows.Media.Brushes.Green;                   
                }
                else
                {
                    StatusTextBlock.Text = "Sign up failed. Please try again.";
                    StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                }
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error: {ex.Message}";
                StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
            }
            finally
            {
                SignupButton.IsEnabled = true;
                PhoneTextBox.IsEnabled = true;
                UsernameTextBox.IsEnabled = true;
                PasswordBox.IsEnabled = true;
                ConfirmPasswordBox.IsEnabled = true;
            }
        }

        private async Task<bool> SignupUserAsync(string phone, string username, string password)
        {

            client = new TcpClient();
            client.Connect(IPAddress.Parse("127.0.0.1"), 6000);
            NetworkStream stream = client.GetStream();

            var request = new Request<object>
            {
                Type = "create",
                Data = new
                {
                    PhoneNumber = phone,
                    Username = username,
                    Password = password
                }
            };

            string userObj = JsonConvert.SerializeObject(request);

            byte[] data = Encoding.UTF8.GetBytes(userObj);
            stream.Write(data, 0, data.Length);
            
            byte[] buffer = new byte[1024];
            int bytesRead = stream.Read(buffer, 0, buffer.Length);
            string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

            if (message.Equals("SUCCESS"))
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
}

