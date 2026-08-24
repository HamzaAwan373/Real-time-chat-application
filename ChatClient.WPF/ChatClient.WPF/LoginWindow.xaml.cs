using ChatClient.WPF.Common;
using ChatClient.WPF.Models;
using Newtonsoft.Json;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;

namespace ChatClient.WPF
{
    public partial class LoginWindow : Window
    {        
        private TcpClient _client;
        private int _userId;
        private string _userName;

        public LoginWindow()
        {
            InitializeComponent();

            Loaded += (s, e) => UsernameTextBox.Focus();
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                StatusTextBlock.Text = "Please enter both fields.";
                StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                return;
            }


            LoginButton.IsEnabled = false;
            UsernameTextBox.IsEnabled = false;
            PasswordBox.IsEnabled = false;
            StatusTextBlock.Text = "Connecting...";
            StatusTextBlock.Foreground = System.Windows.Media.Brushes.Gray;

            try
            {
                _client = new TcpClient();
                _client.Connect(IPAddress.Parse("127.0.0.1"), 6000);
                NetworkStream stream = _client.GetStream();

                LoginUser user = new LoginUser();
                user.phoneNumber = UsernameTextBox.Text;
                user.password = PasswordBox.Password;

                Request<LoginUser> request = new Request<LoginUser>();
                request.Type = "login";
                request.Data = user;

                string userObj = JsonConvert.SerializeObject(request);

                byte[] data = Encoding.UTF8.GetBytes(userObj);
                stream.Write(data, 0, data.Length);

                byte[] buffer = new byte[1024];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                string[] mes = message.Split(',');               

                if (mes[0].Equals("null") && mes[0].Equals("null"))
                {
                    StatusTextBlock.Text = "Invalid username or password.";
                    StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
                }
                else
                {
                    _userId = int.Parse(mes[0]);
                    _userName = mes[1];                   
                    var mainWindow = new MainWindow(_client, _userId, _userName);
                    mainWindow.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error: {ex.Message}";
                StatusTextBlock.Foreground = System.Windows.Media.Brushes.Red;
            }
            finally
            {
                LoginButton.IsEnabled = true;
                UsernameTextBox.IsEnabled = true;
                PasswordBox.IsEnabled = true;
            }
        }

        private void SignUpLink_Click(object sender, RoutedEventArgs e)
        {
            var signupWindow = new SignupWindow();
            signupWindow.Owner = this;
            signupWindow.ShowDialog();
            

            StatusTextBlock.Text = "Please login with your new account.";
            StatusTextBlock.Foreground = System.Windows.Media.Brushes.Green;
        }

    }
}