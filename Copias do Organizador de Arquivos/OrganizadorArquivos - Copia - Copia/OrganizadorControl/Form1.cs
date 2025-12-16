
using Syste;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;
using System.ServiceProcess;


namespace OrganizadorControl
{
    public partial class Form1 : Form
    {
        private string configPath = @"C:\AutoComput\OrganizadorArquivos\config.json";
        private string serviceName = "OrganizadorService";

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadConfig();
        }

        private void LoadConfig()
        {
            if (File.Exists(configPath))
            {
                string json = File.ReadAllText(configPath);
                var config = JsonSerializer.Deserialize<ServiceConfig>(json);
                txtPasta.Text = config.PastaAlvo;
                numIntervalo.Value = config.IntervaloMinutos;
            }
        }

        private void btnSalvar_Click(object sender, EventArgs e)
        {
            var config = new ServiceConfig
            {
                PastaAlvo = txtPasta.Text,
                IntervaloMinutos = (int)numIntevalo.Value
            };

            string directory = Path.GetDirectoryName(configPath);
            if (Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(configPath, JsonSerializer.Serialize(config));
            MessageBox.Show("Configuração Salva!!");
        }

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "sc",
                    Arguments = $"start {serviceName}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                MessageBox.Show("Serviço Iniciado!!");
            }
            catch (Exception ex) 
            {
                MessageBox.Show($"Erro ao Iniciar: {ex.Message}");
            }
        }

        private void btnParar_Click(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "sc",
                    Argumets = $"stop {serviceName}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
                MessageBox.Show("Serviço Parado!!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao Parar: {ex.Message}");
            }
        }

        private void txtPasta_TextChanged(object sender, EventArgs e)
        {

        }

        private void btnStatus_Click(object sender, EventArgs e)
        {
            string serviceName = "OrganizadorService" 
                try
            {
                ServiceController sc = new ServiceController(serviceName);
                MessageBox.Show($"Status Atual: {sc.Status}", "Status do Serviço",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao Verificar status: {ex.Message}", "Erro",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    public class ServiceConfig
    {
        public string PastaAlvo { get; set; }
        public int IntervaloMinutos { get; set; }
        public Dictionary, string CaminhosPersonalizados { get; set; }
    }
}
