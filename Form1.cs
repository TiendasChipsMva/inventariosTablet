using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Net;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace InventariosTablet
{
    public partial class Form1 : Form
    {
        // campo para mantener las líneas completas del archivo y evitar volver a leer el archivo
        private List<string> sucursalLines = new List<string>();
        public Form1()
        {
            InitializeComponent();
            CargarSucursales();

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            
        }

        

        private void btnExcel_Click(object sender, EventArgs e)
        {
            //Form2 form = new Form2();
            //form.Show();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            
        }



        private void CargarSucursales()
        {
            // Ruta relativa a la carpeta "sucursales" dentro de la salida del ejecutable
            string carpetaSucursales = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sucursales");
            string rutaArchivo = Path.Combine(carpetaSucursales, "sucursales.txt");

            try
            {
                comboBox1.Items.Clear();
                sucursalLines.Clear();

                if (!File.Exists(rutaArchivo))
                {
                    MessageBox.Show("No se encontró el archivo de sucursales en: " + rutaArchivo, "Archivo no encontrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string[] lineas = File.ReadAllLines(rutaArchivo, Encoding.UTF8);

                foreach (string rawLine in lineas)
                {
                    if (string.IsNullOrWhiteSpace(rawLine))
                        continue;

                    string linea = rawLine.Trim();

                    // Ignorar posibles cabeceras que contengan texto identificador
                    string lower = linea.ToLowerInvariant();
                    if (lower.Contains("nombre") && (lower.Contains("ip") || lower.Contains("servidor")))
                        continue;

                    // Suponemos formato: nombre|ip|bd
                    string[] partes = linea.Split('|');
                    if (partes.Length >= 1)
                    {
                        string nombre = partes[0].Trim();
                        if (!string.IsNullOrEmpty(nombre))
                        {
                            comboBox1.Items.Add(nombre);
                            sucursalLines.Add(linea); // guardamos la línea completa para uso posterior
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar las sucursales: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnConectar_Click(object sender, EventArgs e)
        {
            int indiceSeleccionado = comboBox1.SelectedIndex;

            if (indiceSeleccionado < 0 || indiceSeleccionado >= sucursalLines.Count)
            {
                MessageBox.Show("Selecciona una sucursal válida.", "Atención", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Obtener la línea ya almacenada al poblar el ComboBox
            string lineaSeleccionada = sucursalLines[indiceSeleccionado];

            // Dividir la línea en partes utilizando el carácter "|"
            string[] partes = lineaSeleccionada.Split('|');

            if (partes.Length >= 3)
            {
                string sucursal = partes[0].Trim();
                string servidor = partes[1].Trim();
                string basedatos = partes[2].Trim();

                try
                {
                    // Abrir Form2 pasando los parámetros necesarios para conectar a SQL
                    Form2 form2 = new Form2(sucursal, servidor, basedatos);
                    form2.Show();
                }
                catch (Exception ex)
                {
                    CustomMessageBox.Show("Error al abrir la conexión/ventana: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("La línea seleccionada no tiene el formato correcto (nombre|ip|bd).", "Formato inválido", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public class CustomMessageBox
        {
            public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
            {
                Form form = new Form();
                form.Text = caption;

                Label label = new Label();
                label.Text = text;
                label.Dock = DockStyle.Fill;
                label.TextAlign = ContentAlignment.MiddleCenter;
                label.Font = new Font(label.Font.FontFamily, 28); // Tamaño de fuente personalizado

                form.Controls.Add(label);

                switch (buttons)
                {
                    case MessageBoxButtons.OK:
                        form.ClientSize = new Size(500, 300);
                        Button okButton = new Button();
                        okButton.Text = "OK";
                        okButton.DialogResult = DialogResult.OK;
                        okButton.Dock = DockStyle.Bottom;
                        okButton.Height = 80;
                        okButton.Width = 100;
                        form.Controls.Add(okButton);
                        break;
                    // Agregar otros casos según sea necesario

                    default:
                        break;
                }

                return form.ShowDialog();
            }
        }

        private void btnNewSuc_Click(object sender, EventArgs e)
        {
            
            string servidor = "192.168.1.200";
            string basedatos = "Inventarios";
            string usuario = "usistemas";
            string password = "Chips!admin1";

            string connectionString = $"Data Source={servidor};Initial Catalog={basedatos};User Id={usuario};Password={password};Connect Timeout=10";

            // Ruta relativa a la carpeta "sucursales" dentro de la salida del ejecutable
            string carpetaSucursales = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "sucursales");
            string rutaArchivo = Path.Combine(carpetaSucursales, "sucursales.txt");

            try
            {
                using (var cnn = new SqlConnection(connectionString))
                {
                    cnn.Open();

                    using (var cmd = new SqlCommand(@"SELECT REPLACE (nombreSucursal, 'CHIPS','')[nombreSucursal], ipServidor, bd FROM SucursalesInventario order by nombreSucursal", cnn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        var lineas = new List<string>();

                        while (reader.Read())
                        {
                            // Usar Convert.ToString para manejar DBNull sin lanzar excepción
                            string nombre = Convert.ToString(reader["nombreSucursal"]);
                            string ip = Convert.ToString(reader["ipServidor"]);
                            string bd = Convert.ToString(reader["bd"]);

                            // Separador cambiado a pipe '|'
                            lineas.Add($"{nombre}|{ip}|{bd}");
                        }

                        // Asegurar que la carpeta existe
                        if (!Directory.Exists(carpetaSucursales))
                            Directory.CreateDirectory(carpetaSucursales);

                        // Sobrescribir el archivo con los registros obtenidos
                        File.WriteAllLines(rutaArchivo, lineas, Encoding.UTF8);

                        MessageBox.Show($"Nuevas Sucursales agregadas", "Exportación completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al obtener o escribir los datos: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

}
