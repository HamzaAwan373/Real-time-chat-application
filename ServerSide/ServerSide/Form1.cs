using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Policy;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ServerSide
{
    public partial class Form1 : Form
    {
        static string Constr = "Data Source=Malik-Hamza;Initial Catalog=RealTimeChat;Integrated Security=true;TrustServerCertificate=true;";
        SqlConnection Con = null;
        List<ClientInfo> onlineClients = new List<ClientInfo>();

        public Form1()
        {
            CheckForIllegalCrossThreadCalls = false;
            InitializeComponent();
            Con = new SqlConnection(Constr);
        }

        public class ClientInfo
        {
            public TcpClient Client { get; set; }
            public int id { get; set; }
            public string userName { get; set; }
            public ClientInfo(TcpClient c, int id, string name)
            {
                this.Client = c;
                this.id = id;
                this.userName = name;
            }
        }
        public class Request<T>
        {
            public string Type { get; set; }
            public T Data { get; set; }
        }

        public class CreateUser
        {
            public string phoneNumber { get; set; }
            public string userName { get; set; }
            public string password { get; set; }

        }

        public class LoginUser
        {
            public string phoneNumber { get; set; }
            public string password { get; set; }
        }

        public class Message
        {
            public int conversationId { get; set; }
            public int senderId { get; set; }
            public string messageText { get; set; }
            public DateTime dateTime { get; set; }
        }

        public class SendMessageRequest
        {
            public int SenderId { get; set; }
            public int ReceiverId { get; set; }
            public int ConversationId { get; set; }
            public string MessageText { get; set; }
        }

        public class LoadContactsRequest
        {
            public int UserId { get; set; }
        }

        public class AddContactRequest
        {
            public int UserId { get; set; }
            public string PhoneNumber { get; set; }
        }

        public class LoadMessagesRequest
        {
            public int UserId { get; set; }
            public int ContactId { get; set; }
        }
        public class Contact
        {
            public int UserId { get; set; }
            public string Username { get; set; }
            //public string LastMessage { get; set; }
            public int UnreadCount { get; set; }
        }

        public class MarkReadDto
        {
            public int UserId { get; set; }
            public int ContactId { get; set; }
        }

        public void HandleClient(TcpClient client)
        {
            NetworkStream stream = client.GetStream();
            byte[] buffer = new byte[1024];

            try
            {
                while (true)
                {
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);

                    //CLIENT DISCONNECTED
                    if (bytesRead == 0)
                    {
                        RemoveClient(client);
                        break;
                    }

                    string Alldata = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    Request<object> req = JsonConvert.DeserializeObject<Request<object>>(Alldata);

                    if (req.Type.Equals("create"))
                    {
                        CreateUser user = JsonConvert.DeserializeObject<CreateUser>(req.Data.ToString());
                        Task.Run(() => HandleCreate(client, user));
                    }
                    else if (req.Type.Equals("login"))
                    {
                        LoginUser user = JsonConvert.DeserializeObject<LoginUser>(req.Data.ToString());
                        Task.Run(() => HandleLogin(client, user));
                    }
                    else if (req.Type.Equals("send_message"))
                    {
                        var msg = JsonConvert.DeserializeObject<SendMessageRequest>(req.Data.ToString());
                        Task.Run(() => HandleMessage(client, msg));
                    }
                    else if (req.Type.Equals("load_contacts"))
                    {
                        var user = JsonConvert.DeserializeObject<LoadContactsRequest>(req.Data.ToString());
                        Task.Run(() => HandleLoadContacts(client, user.UserId));
                    }
                    else if (req.Type.Equals("add_contact"))
                    {
                        var user = JsonConvert.DeserializeObject<AddContactRequest>(req.Data.ToString());
                        Task.Run(() => HandleAddContact(client, user));
                    }
                    else if (req.Type.Equals("load_messages"))
                    {
                        var user = JsonConvert.DeserializeObject<LoadMessagesRequest>(req.Data.ToString());
                        Task.Run(() => HandleLoadMessages(client, user));
                    }
                    else if (req.Type.Equals("send_message"))
                    {
                        var msg = JsonConvert.DeserializeObject<SendMessageRequest>(req.Data.ToString());
                        Task.Run(() => HandleMessage(client, msg));
                    }
                    else if (req.Type.Equals("mark_read"))
                    {
                        var mark = JsonConvert.DeserializeObject<MarkReadDto>(req.Data.ToString());
                        Task.Run(() => HandleMarkRead(mark));
                    }
                }
            }
            catch (Exception ex)
            {
                richTextLogs.Text += ex.Message + "\n";
                //If exception → client disconnected
                RemoveClient(client);
            }
        }

        private void RemoveClient(TcpClient client)
        {
            lock (onlineClients)
            {
                var c = onlineClients.FirstOrDefault(x => x.Client == client);

                if (c != null)
                {
                    onlineClients.Remove(c);

                    richTextLogs.Text += $"{c.userName} disconnected\n";
                }
            }

            try
            {
                client.Close();
            }
            catch (Exception ex) 
            {
                richTextLogs.Text += ex.Message + "\n";
            }
        }

        public void HandleCreate(TcpClient client, CreateUser user)
        {
            NetworkStream stream = client.GetStream();
            try
            {
                lock (Con)
                {
                    Con.Open();
                    SqlCommand cmd = new SqlCommand("sp_RegisterUser", Con);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@PhoneNumber", user.phoneNumber);
                    cmd.Parameters.AddWithValue("@userName", user.userName);
                    cmd.Parameters.AddWithValue("@Password", user.password);

                    SqlDataReader reader = cmd.ExecuteReader();

                    reader.Read();
                    string message = reader["Status"].ToString();

                    byte[] data = Encoding.UTF8.GetBytes(message);
                    stream.Write(data, 0, data.Length);
                    reader.Close();
                    Con.Close();


                    richTextLogs.Text += $"User Created Successfully. Username: {user.userName}\n";


                }
            }
            catch (Exception ex)
            {

                richTextLogs.Text += ex.Message + "\n";

            }
        }

        public void HandleLogin(TcpClient client, LoginUser user)
        {
            NetworkStream stream = client.GetStream();
            try
            {
                lock (Con)
                {
                    Con.Open();
                    SqlCommand cmd = new SqlCommand("sp_LoginUser", Con);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@PhoneNumber", user.phoneNumber);
                    cmd.Parameters.AddWithValue("@Password", user.password);

                    SqlDataReader reader = cmd.ExecuteReader();

                    reader.Read();
                    string mess = reader["Status"].ToString();
                    string message;
                    if (mess.Equals("SUCCESS"))
                    {
                        int userId = int.Parse(reader["UserId"].ToString());
                        string username = reader["Username"].ToString();

                        message = userId + "," + username;

                        lock (onlineClients)
                        {
                            onlineClients.Add(new ClientInfo(client, userId, username));
                        }
                        richTextLogs.Text += $"User logged In. Username: {username}\n";
                    }
                    else
                    {
                        message = "null,null";
                    }

                    byte[] data = Encoding.UTF8.GetBytes(message);
                    stream.Write(data, 0, data.Length);

                    reader.Close();
                    Con.Close();
                }
            }
            catch (Exception ex)
            {
                richTextLogs.Text += ex.Message + "\n";
            }


        }

        public void HandleAddContact(TcpClient client, AddContactRequest req)
        {
            NetworkStream stream = client.GetStream();

            try
            {
                int contactUserId = 0;

                lock (Con)
                {
                    Con.Open();


                    SqlCommand cmd = new SqlCommand(
                        "SELECT UserId, Username FROM Users WHERE PhoneNumber = @phone", Con);

                    cmd.Parameters.AddWithValue("@phone", req.PhoneNumber);

                    SqlDataReader reader = cmd.ExecuteReader();

                    if (!reader.Read())
                    {
                        SendResponse(stream, "add_contact_response", new { Status = "NOT_FOUND" });
                        reader.Close();
                        Con.Close();
                        return;
                    }

                    contactUserId = Convert.ToInt32(reader["UserId"]);
                    string username = reader["Username"].ToString();

                    reader.Close();


                    SqlCommand checkCmd = new SqlCommand(
                        "SELECT COUNT(*) FROM Contacts WHERE UserId=@u AND ContactUserId=@c", Con);

                    checkCmd.Parameters.AddWithValue("@u", req.UserId);
                    checkCmd.Parameters.AddWithValue("@c", contactUserId);

                    int exists = (int)checkCmd.ExecuteScalar();

                    if (exists > 0)
                    {
                        SendResponse(stream, "add_contact_response", new { Status = "ALREADY_EXISTS" });
                        Con.Close();
                        return;
                    }


                    SqlCommand insertCmd = new SqlCommand(
                        "INSERT INTO Contacts (UserId, ContactUserId) VALUES (@u, @c)", Con);

                    insertCmd.Parameters.AddWithValue("@u", req.UserId);
                    insertCmd.Parameters.AddWithValue("@c", contactUserId);

                    insertCmd.ExecuteNonQuery();

                    Con.Close();


                    SendResponse(stream, "add_contact_response", new
                    {
                        Status = "SUCCESS",
                        UserId = contactUserId,
                        Username = username
                    });
                }
            }
            catch(Exception ex)
            {
                richTextLogs.Text += ex.Message + "\n";
                RemoveClient(client);
            }
        }

        public void SendResponse(NetworkStream stream, string type, object data)
        {
            try
            {
                var res = new Request<object>
                {
                    Type = type,
                    Data = data
                };

                string json = JsonConvert.SerializeObject(res);
                byte[] bytes = Encoding.UTF8.GetBytes(json);

                stream.Write(bytes, 0, bytes.Length);
            }
            catch (Exception ex)
            {
                richTextLogs.Text += ex.Message + "\n";
            }
        }



        public void HandleLoadContacts(TcpClient client, int userId)
        {
            NetworkStream stream = client.GetStream();

            try
            {
                List<Contact> contacts = new List<Contact>();

                lock (Con)
                {
                    Con.Open();

                    string query = @"SELECT u.UserId, u.Username,c.UnreadCount FROM Contacts c
                                    JOIN Users u ON c.ContactUserId = u.UserId WHERE c.UserId = @UserId";

                    SqlCommand cmd = new SqlCommand(query, Con);
                    cmd.Parameters.AddWithValue("@UserId", userId);

                    SqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        contacts.Add(new
                        Contact
                        {
                            UserId = Convert.ToInt32(reader["UserId"]),
                            Username = reader["Username"].ToString(),
                            UnreadCount = Convert.ToInt32(reader["UnreadCount"].ToString())
                        });
                    }

                    reader.Close();
                    Con.Close();
                }


                var response = new Request<List<Contact>>
                {
                    Type = "contacts_list",
                    Data = contacts
                };

                string json = JsonConvert.SerializeObject(response);
                byte[] dataBytes = Encoding.UTF8.GetBytes(json);

                stream.Write(dataBytes, 0, dataBytes.Length);
            }
            catch (Exception ex)
            {
                richTextLogs.Text += ex.Message + "\n";
                RemoveClient(client);
            }
        }

        public void HandleLoadMessages(TcpClient client, LoadMessagesRequest req)
        {
            NetworkStream stream = client.GetStream();

            try
            {
                List<object> messages = new List<object>();

                lock (Con)
                {
                    Con.Open();
                    SqlCommand cmdConv = new SqlCommand(@"
                                SELECT c.ConversationId
                                FROM Conversations c
                                JOIN ConversationParticipants p1 ON c.ConversationId = p1.ConversationId
                                JOIN ConversationParticipants p2 ON c.ConversationId = p2.ConversationId
                                WHERE p1.UserId = @u1 AND p2.UserId = @u2", Con);

                    cmdConv.Parameters.AddWithValue("@u1", req.UserId);
                    cmdConv.Parameters.AddWithValue("@u2", req.ContactId);

                    object convIdObj = cmdConv.ExecuteScalar();

                    if (convIdObj == null)
                    {
                        Con.Close();

                        SendResponse(stream, "messages_list", messages);
                        return;
                    }

                    int convId = Convert.ToInt32(convIdObj);


                    SqlCommand cmd = new SqlCommand(@"
                                SELECT SenderId, MessageText, SentAt
                                FROM Messages
                                WHERE ConversationId = @cid
                                ORDER BY SentAt", Con);

                    cmd.Parameters.AddWithValue("@cid", convId);

                    SqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        messages.Add(new
                        {
                            SenderId = Convert.ToInt32(reader["SenderId"]),
                            MessageText = reader["MessageText"].ToString(),
                            SentAt = Convert.ToDateTime(reader["SentAt"])
                        });
                    }

                    reader.Close();
                    Con.Close();
                }

                SendResponse(stream, "messages_list", messages);
            }
            catch(Exception ex)
            {
                richTextLogs.Text += ex.Message + "\n";
                RemoveClient(client);
            }
        }


        public void HandleMessage(TcpClient client, SendMessageRequest msg)
        {
            try
            {
                int conversationId = 0;
                string senderName = "";

                lock (Con)
                {
                    Con.Open();


                    SqlCommand nameCmd = new SqlCommand(
                        "SELECT Username FROM Users WHERE UserId = @id", Con);

                    nameCmd.Parameters.AddWithValue("@id", msg.SenderId);
                    senderName = nameCmd.ExecuteScalar()?.ToString();


                    SqlCommand cmd = new SqlCommand(@"
                                SELECT c.ConversationId
                                FROM Conversations c
                                JOIN ConversationParticipants p1 ON c.ConversationId = p1.ConversationId
                                JOIN ConversationParticipants p2 ON c.ConversationId = p2.ConversationId
                                WHERE p1.UserId = @u1 AND p2.UserId = @u2", Con);

                    cmd.Parameters.AddWithValue("@u1", msg.SenderId);
                    cmd.Parameters.AddWithValue("@u2", msg.ReceiverId);

                    object result = cmd.ExecuteScalar();

                    if (result == null)
                    {
                        SqlCommand createConv = new SqlCommand(
                            "INSERT INTO Conversations DEFAULT VALUES; SELECT SCOPE_IDENTITY();", Con);

                        conversationId = Convert.ToInt32(createConv.ExecuteScalar());

                        SqlCommand p1 = new SqlCommand(
                            "INSERT INTO ConversationParticipants VALUES (@cid, @uid)", Con);
                        p1.Parameters.AddWithValue("@cid", conversationId);
                        p1.Parameters.AddWithValue("@uid", msg.SenderId);
                        p1.ExecuteNonQuery();

                        SqlCommand p2 = new SqlCommand(
                            "INSERT INTO ConversationParticipants VALUES (@cid, @uid)", Con);
                        p2.Parameters.AddWithValue("@cid", conversationId);
                        p2.Parameters.AddWithValue("@uid", msg.ReceiverId);
                        p2.ExecuteNonQuery();
                    }
                    else
                    {
                        conversationId = Convert.ToInt32(result);
                    }


                    SqlCommand insert = new SqlCommand(@"
                                INSERT INTO Messages (ConversationId, SenderId, MessageText)
                                VALUES (@cid, @sid, @text)", Con);

                    insert.Parameters.AddWithValue("@cid", conversationId);
                    insert.Parameters.AddWithValue("@sid", msg.SenderId);
                    insert.Parameters.AddWithValue("@text", msg.MessageText);
                    insert.ExecuteNonQuery();


                    SqlCommand addCon = new SqlCommand(@"
                                IF NOT EXISTS (SELECT 1 FROM Contacts 
                                WHERE UserId = @receiver AND ContactUserId = @sender)
                                INSERT INTO Contacts (UserId, ContactUserId)
                                VALUES (@receiver, @sender)", Con);

                    addCon.Parameters.AddWithValue("@receiver", msg.ReceiverId);
                    addCon.Parameters.AddWithValue("@sender", msg.SenderId);
                    addCon.ExecuteNonQuery();

                    Con.Close();
                }


                ClientInfo receiver;

                lock (onlineClients)
                {
                    receiver = onlineClients.FirstOrDefault(c => c.id == msg.ReceiverId);
                }

                if (receiver != null)
                {
                    SendResponse(receiver.Client.GetStream(), "receive_message", new
                    {
                        SenderId = msg.SenderId,
                        MessageText = msg.MessageText,
                        SentAt = DateTime.Now,
                        Username = senderName
                    });
                }
                else
                {
                    lock (Con)
                    {
                        Con.Open();
                        string query = @"UPDATE Contacts SET UnreadCount = UnreadCount + 1 
                                WHERE UserId = @ReceiverId AND ContactUserId = @SenderId";

                        SqlCommand cmd = new SqlCommand(query, Con);
                        cmd.Parameters.AddWithValue("@ReceiverId", msg.ReceiverId);
                        cmd.Parameters.AddWithValue("@SenderId", msg.SenderId);
                        cmd.ExecuteNonQuery();
                        Con.Close();

                    }
                }
            }
            catch(Exception ex)
            {
                richTextLogs.Text += ex.Message + "\n";
                RemoveClient(client);
            }
        }

        public void HandleMarkRead(MarkReadDto mark)
        {
            try
            {
                lock (Con)
                {
                    Con.Open();
                    string query = @"UPDATE Contacts SET UnreadCount = 0 WHERE UserId = @UserID AND ContactUserId = @ContactId
";
                    SqlCommand cmd = new SqlCommand(query, Con);
                    cmd.Parameters.AddWithValue("@UserID", mark.UserId);
                    cmd.Parameters.AddWithValue("@ContactId", mark.ContactId);
                    cmd.ExecuteNonQuery();
                    Con.Close();

                }
            }
            catch (Exception ex)
            {                
                richTextLogs.Text += ex.Message + "\n";
            }
        }



        private void btnStartServer_Click(object sender, EventArgs e)
        {

            Task.Run(() =>
            {
                TcpListener listener = new TcpListener(IPAddress.Parse("127.0.0.1"), 6000);
                listener.Start();
                richTextLogs.Text = "Server Started\n";

                while (true)
                {
                    TcpClient client = listener.AcceptTcpClient();
                    Task.Run(() => { HandleClient(client); });
                }
            });



        }
    }
}
