using ChatClient.WPF.Common;
using ChatClient.WPF.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using static System.Net.Mime.MediaTypeNames;

namespace ChatClient.WPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private TcpClient client;
        private int userId;
        private string userName;
        private MainViewModel viewModel;
        private int selectedContactId;

        public MainWindow(TcpClient c, int id, string name)
        {
            InitializeComponent();
            viewModel = new MainViewModel();
            this.DataContext = viewModel;
            client = c;
            userId = id;
            userName = name;

            ChatContactNameTextBlock.Text = "Select a contact";
            UserIdTextBlock.Text = $"User ID: {userId}";
            UserNameTextBlock.Text = $"User: {userName}";

            // Start listening and request contacts...

            Task.Run(() => ListenServer());
            Task.Run(() => RequestContacts());
        }



        public void ListenServer()
        {
            try
            {
                NetworkStream stream = client.GetStream();
                byte[] buffer = new byte[4096];

                while (true)
                {
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0)
                    {
                        MessageBox.Show("Disconnected from server");
                        break;
                    }

                    string json = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    var res = JsonConvert.DeserializeObject<Request<object>>(json);
                    HandleServerResponse(res);
                }
            }
            catch
            {
                MessageBox.Show("Connection lost");
            }
        }


        public void HandleServerResponse(Request<object> res)
        {
            switch (res.Type)
            {
                case "contacts_list":
                    var contacts = JsonConvert.DeserializeObject<List<Contact>>(res.Data.ToString());
                    LoadContacts(contacts);
                    break;


                case "messages_list":

                    var msgs = JsonConvert.DeserializeObject<List<MessageDTO>>(res.Data.ToString());
                    DisplayMessages(msgs);
                    break;

                case "receive_message":
                    var msgData = JsonConvert.DeserializeObject<ReceiveMessageData>(res.Data.ToString());
                    int senderId = msgData.SenderId;
                    string text = msgData.MessageText;
                    DateTime time = msgData.SentAt;
                    string username = msgData.Username;
                    Dispatcher.Invoke(() =>
                    {
                        if (senderId == selectedContactId)
                        {
                            AddMessageToChat(text, false, time);
                            MessageScrollViewer.ScrollToBottom();
                            // Clear local unread
                            var contact = viewModel.Contacts.FirstOrDefault(c => c.UserId == senderId);
                            if (contact != null)
                            {
                                contact.UnreadCount = 0;
                            }
                        }
                        else
                        {
                            var contact = viewModel.Contacts.FirstOrDefault(c => c.UserId == senderId);
                            if (contact == null)
                            {
                                viewModel.Contacts.Add(new ContactViewModel
                                {
                                    UserId = senderId,
                                    Username = username,
                                    UnreadCount = 1,
                                });
                            }
                            else
                            {
                                contact.LastMessage = text;
                                contact.UnreadCount++;   // increment local
                            }
                        }
                    });
                    break;

                case "add_contact_response":


                    var result = res.Data.ToString();

                    dynamic obj = JsonConvert.DeserializeObject(result);

                    string status = obj.Status;

                    if (status == "SUCCESS")
                    {
                        Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show("Contact added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                            RequestContacts();
                        });
                    }
                    else if (status == "NOT_FOUND")
                    {
                        Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show("Failed to add contact. User may not exist.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        });
                    }
                    else if (status == "ALREADY_EXISTS")
                    {
                        Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show("Failed to add contact. User may Already exist.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        });
                    }

                    break;
            }
        }


        public void RequestContacts()
        {
            try
            {
                var req = new Request<object>
                {
                    Type = "load_contacts",
                    Data = new { UserId = userId }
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
        }

        private void LoadContacts(List<Contact> contacts)
        {
            Dispatcher.Invoke(() =>
            {
                viewModel.Contacts.Clear();
                foreach (var c in contacts)
                {
                    viewModel.Contacts.Add(new ContactViewModel
                    {
                        UserId = c.UserId,
                        Username = c.Username,
                        UnreadCount = c.UnreadCount
                    });
                }
            });
        }

        public void RequestLoadMessages(int contactId)
        {
            var req = new Request<object>
            {
                Type = "load_messages",
                Data = new
                {
                    UserId = userId,
                    ContactId = contactId
                }
            };

            string json = JsonConvert.SerializeObject(req);
            byte[] data = Encoding.UTF8.GetBytes(json);

            NetworkStream stream = client.GetStream();
            stream.Write(data, 0, data.Length);
        }

        public void SendMessage(string text)
        {
            var req = new Request<object>
            {
                Type = "send_message",
                Data = new
                {
                    SenderId = userId,
                    SenderName = userName,
                    ReceiverId = selectedContactId,
                    MessageText = text
                }
            };

            string json = JsonConvert.SerializeObject(req);
            byte[] data = Encoding.UTF8.GetBytes(json);

            NetworkStream stream = client.GetStream();
            stream.Write(data, 0, data.Length);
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
        }

        private void DisplayMessages(List<MessageDTO> messages)
        {
            Dispatcher.Invoke(() =>
            {
                viewModel.Messages.Clear();
                foreach (var m in messages)
                {
                    viewModel.Messages.Add(new MessageViewModel
                    {
                        MessageText = m.MessageText,
                        SentAt = m.SentAt,
                        IsOwn = m.SenderId == userId
                    });
                }
                
                MessageScrollViewer.ScrollToBottom();
            });
        }

        private void AddMessageToChat(string text, bool isOwn, DateTime sentAt)
        {
            Dispatcher.Invoke(() =>
            {
                viewModel.Messages.Add(new MessageViewModel
                {
                    MessageText = text,
                    SentAt = sentAt,
                    IsOwn = isOwn
                });
                MessageScrollViewer.ScrollToBottom();
            });
        }

        private void RequestMarkMessagesAsRead(int contactId)
        {
            try
            {
                var request = new Request<MarkReadDto>
                {
                    Type = "mark_read",
                    Data = new MarkReadDto{ UserId = userId, ContactId = contactId }
                };
                string json = JsonConvert.SerializeObject(request);
                byte[] data = Encoding.UTF8.GetBytes(json);
                var stream = client.GetStream();
                stream.Write(data, 0, data.Length);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Mark read error: {ex.Message}");
            }
        }

        private void ContactListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = ContactListBox.SelectedItem as ContactViewModel;
            if (selected != null)
            {
                ChatContactNameTextBlock.Text = selected.Username;
                ContactClicked(selected.UserId);
            }
            else
            {
                ChatContactNameTextBlock.Text = "Select a contact";
            }
        }

        private void ContactClicked(int contactId)
        {
            var contact = viewModel.Contacts.FirstOrDefault(c => c.UserId == contactId);
            if (contact != null)
            {
                contact.UnreadCount = 0;
                viewModel.SelectedContact = contact;
            }

            selectedContactId = contactId;
            RequestLoadMessages(contactId);
            RequestMarkMessagesAsRead(contactId);
        }


        private void AddContact_Click(object sender, RoutedEventArgs e)
        {
            var addContact = new AddContactWindow(client, userId);
            addContact.Owner = this;
            addContact.ShowDialog();
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            string msg = MessageTextBox.Text.Trim();
            if (string.IsNullOrEmpty(msg) || selectedContactId == -1) return;
            SendMessage(msg);

            AddMessageToChat(msg, true, DateTime.Now);
            MessageTextBox.Text = "";
        }

        private void MessageTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
