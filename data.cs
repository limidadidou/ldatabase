using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LDatabase
{
    class Program
    {
        private static readonly string BaseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LDatabase_Storage");
        private static readonly string UsersFile = Path.Combine(BaseDir, "users.db");
        private static Dictionary<string, string> users = new Dictionary<string, string>();
        private static string currentUser = null;

        static void Main(string[] args)
        {
            InitializeStorage();

            while (true)
            {
                if (currentUser == null)
                {
                    ShowAuthMenu();
                }
                else
                {
                    ShowDashboard();
                }
            }
        }

        private static void InitializeStorage()
        {
            if (!Directory.Exists(BaseDir))
            {
                Directory.CreateDirectory(BaseDir);
            }

            if (File.Exists(UsersFile))
            {
                string[] lines = File.ReadAllLines(UsersFile);
                foreach (string line in lines)
                {
                    if (!string.IsNullOrWhiteSpace(line))
                    {
                        string[] parts = line.Split(':');
                        if (parts.Length == 2)
                        {
                            users[parts[0]] = parts[1];
                        }
                    }
                }
            }
        }

        private static void ShowAuthMenu()
        {
            Console.Clear();
            Console.WriteLine("=== LDATABASE - MINI ONEDRIVE ===");
            Console.WriteLine("1. Iniciar Sessao (Login)");
            Console.WriteLine("2. Criar Conta (Registo)");
            Console.WriteLine("3. Sair");
            Console.Write("\nEscolha uma opcao: ");

            string option = Console.ReadLine();

            switch (option)
            {
                case "1":
                    Login();
                    break;
                case "2":
                    Register();
                    break;
                case "3":
                    Environment.Exit(0);
                    break;
                default:
                    Pause("Opcao invalida.");
                    break;
            }
        }

        private static void Register()
        {
            Console.Write("\nNovo Utilizador: ");
            string username = Console.ReadLine().Trim().ToLower();

            if (string.IsNullOrEmpty(username) || username.Contains(":"))
            {
                Pause("Nome de utilizador invalido.");
                return;
            }

            if (users.ContainsKey(username))
            {
                Pause("Esse utilizador ja existe.");
                return;
            }

            Console.Write("Password: ");
            string password = ReadPassword();
            string hash = ComputeSha256Hash(password);

            users[username] = hash;
            File.AppendAllText(UsersFile, string.Format("{0}:{1}{2}", username, hash, Environment.NewLine));

            string userDir = GetUserDirectory(username);
            if (!Directory.Exists(userDir))
            {
                Directory.CreateDirectory(userDir);
            }

            Pause("Conta criada com sucesso! Ja pode iniciar sessao.");
        }

        private static void Login()
        {
            Console.Write("\nUtilizador: ");
            string username = Console.ReadLine().Trim().ToLower();

            Console.Write("Password: ");
            string password = ReadPassword();
            string hash = ComputeSha256Hash(password);

            if (users.ContainsKey(username) && users[username] == hash)
            {
                currentUser = username;
                string userDir = GetUserDirectory(currentUser);
                if (!Directory.Exists(userDir))
                {
                    Directory.CreateDirectory(userDir);
                }
            }
            else
            {
                Pause("Credenciais incorretas.");
            }
        }

        private static void ShowDashboard()
        {
            Console.Clear();
            Console.WriteLine(string.Format("=== LDATABASE | Utilizador: {0} ===", currentUser));
            Console.WriteLine("1. Listar Ficheiros");
            Console.WriteLine("2. Fazer Upload (Enviar para a Cloud)");
            Console.WriteLine("3. Fazer Download (Guardar no PC)");
            Console.WriteLine("4. Apagar Ficheiro");
            Console.WriteLine("5. Terminar Sessao (Logout)");
            Console.Write("\nEscolha uma opcao: ");

            string option = Console.ReadLine();

            switch (option)
            {
                case "1":
                    ListFiles();
                    Pause("");
                    break;
                case "2":
                    UploadFile();
                    break;
                case "3":
                    DownloadFile();
                    break;
                case "4":
                    DeleteFile();
                    break;
                case "5":
                    currentUser = null;
                    break;
                default:
                    Pause("Opcao invalida.");
                    break;
            }
        }

        private static void ListFiles()
        {
            string userDir = GetUserDirectory(currentUser);
            string[] files = Directory.GetFiles(userDir);

            Console.WriteLine("\n--- Os seus ficheiros ---");
            if (files.Length == 0)
            {
                Console.WriteLine("(Vazio)");
                return;
            }

            foreach (string file in files)
            {
                FileInfo info = new FileInfo(file);
                Console.WriteLine(string.Format("- {0} ({1} bytes)", info.Name, info.Length));
            }
        }

        private static void UploadFile()
        {
            Console.Write("\nCaminho completo do ficheiro no PC (ex: C:\\temp\\doc.txt): ");
            string sourcePath = Console.ReadLine().Replace("\"", "").Trim();

            if (!File.Exists(sourcePath))
            {
                Pause("Ficheiro nao encontrado.");
                return;
            }

            string fileName = Path.GetFileName(sourcePath);
            string destPath = Path.Combine(GetUserDirectory(currentUser), fileName);

            try
            {
                File.Copy(sourcePath, destPath, true);
                Pause(string.Format("Ficheiro '{0}' enviado com sucesso!", fileName));
            }
            catch (Exception ex)
            {
                Pause("Erro ao fazer upload: " + ex.Message);
            }
        }

        private static void DownloadFile()
        {
            ListFiles();
            Console.Write("\nNome do ficheiro na LDatabase para download: ");
            string fileName = Console.ReadLine().Trim();
            string sourcePath = Path.Combine(GetUserDirectory(currentUser), fileName);

            if (!File.Exists(sourcePath))
            {
                Pause("Esse ficheiro nao existe na sua conta.");
                return;
            }

            Console.Write("Pasta de destino no PC (ex: C:\\Downloads): ");
            string destDir = Console.ReadLine().Replace("\"", "").Trim();

            if (!Directory.Exists(destDir))
            {
                Pause("Pasta de destino invalida.");
                return;
            }

            string destPath = Path.Combine(destDir, fileName);

            try
            {
                File.Copy(sourcePath, destPath, true);
                Pause(string.Format("Download concluido em: {0}", destPath));
            }
            catch (Exception ex)
            {
                Pause("Erro ao fazer download: " + ex.Message);
            }
        }

        private static void DeleteFile()
        {
            ListFiles();
            Console.Write("\nNome do ficheiro a apagar: ");
            string fileName = Console.ReadLine().Trim();
            string filePath = Path.Combine(GetUserDirectory(currentUser), fileName);

            if (!File.Exists(filePath))
            {
                Pause("Ficheiro nao encontrado.");
                return;
            }

            try
            {
                File.Delete(filePath);
                Pause(string.Format("Ficheiro '{0}' apagado.", fileName));
            }
            catch (Exception ex)
            {
                Pause("Erro ao apagar: " + ex.Message);
            }
        }

        private static string GetUserDirectory(string username)
        {
            return Path.Combine(BaseDir, username);
        }

        private static string ComputeSha256Hash(string rawData)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }

        private static string ReadPassword()
        {
            StringBuilder pass = new StringBuilder();
            ConsoleKeyInfo key;
            do
            {
                key = Console.ReadKey(true);
                if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
                {
                    pass.Append(key.KeyChar);
                    Console.Write("*");
                }
                else if (key.Key == ConsoleKey.Backspace && pass.Length > 0)
                {
                    pass.Remove(pass.Length - 1, 1);
                    Console.Write("\b \b");
                }
            } while (key.Key != ConsoleKey.Enter);
            Console.WriteLine();
            return pass.ToString();
        }

        private static void Pause(string message)
        {
            if (!string.IsNullOrEmpty(message))
            {
                Console.WriteLine("\n" + message);
            }
            Console.WriteLine("\nPressione ENTER para continuar...");
            Console.ReadLine();
        }
    }
}