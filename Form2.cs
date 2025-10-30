using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace InventariosTablet
{
    public partial class Form2 : Form
    {
        private string servidor;
        private string basedatos;
        //variable para dar enfoque a txtCodigo o txtCantidad      
        public static int cambio; 
        private string userbd = ConfigurationManager.AppSettings["UserBD"];
        private string passbd = ConfigurationManager.AppSettings["PassBD"];

        public Form2(string sucursal,string servidor, string basedatos)
        {
            InitializeComponent();
            this.servidor = servidor;
            this.basedatos = basedatos;
            label1.Text ="Conexion: "+sucursal;
            txtCodigo.Focus();
            cambio = 1;
            flecha1.Visible = true;
        }

        private void txtCodigo_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (string.IsNullOrEmpty(txtCodigo.Text))
                {
                    CustomMessageBox.Show("Ingrese un código de barras por favor.", "Alto!", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtCodigo.Focus();
                    return;
                }

                if (txtCodAnterior.Text == txtCodigo.Text)
                {
                    CustomMessageBox.Show("ESTE PRODUCTO YA SE INSERTÓ", "Alto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                string codigoBarras = txtCodigo.Text.Trim();

                // Obtener la descripción corta y la unidad
                Tuple<string, string, string, string, string> datos = ObtenerDatosPorCodigoBarras(codigoBarras);

                // Mostrar la descripción en txtDesc y la unidad en txtUnidad
                txtDesc.Text = datos.Item1; //descripcion
                txtUnidad.Text = datos.Item2; //unidad
                txtCodInterno.Text = datos.Item3; //codigointerno
                txtRenglon.Text = datos.Item4; //renglon
                txtCodRenglon2.Text = datos.Item5; //codigorenglon2
                                                   //--------------------------------------------------------------------------------------------------------------
               //CAMBIAR
                cambio = 0;
                flecha1.Visible = false;
                flecha2.Visible = true;
                // poner el foco a cantidad
                txtCant.Focus();
            }
        }

        //con este metodo se obtiene la descripcion, unidad, codigo interno y renglon del producto segun su codigo de barras
        private Tuple<string, string,string, string, string> ObtenerDatosPorCodigoBarras(string codigoBarras)
        {

            // Intentar conectar a la base de datos
            SqlConnection cnn = new SqlConnection();
            cnn.ConnectionString = "Data Source=" + servidor + ";Initial Catalog=" + basedatos + ";User Id="+ userbd + ";Password="+passbd;
            string descripcion = "";
            string unidad = "";
            string codigointerno = "";
            string renglon = "";
            string codRenglon2 = "";

            using (cnn)
            {
                string query = @"SELECT
	                            codigorelacionado,
                                descripcionCorta,
                                unidad,
                                codigoProducto,
                                renglon,
                                (SELECT codigorelacionado FROM genProductosCodigosRelacionadosCat AS gpcr2 WHERE gpcr2.renglon = 2 AND gpcr2.codigoProducto = gpcr1.codigoProducto) AS codRenglon2
                            FROM
                                genProductosCodigosRelacionadosCat AS gpcr1
                            WHERE
                                codigorelacionado = @codigobarras";

                using (SqlCommand command = new SqlCommand(query, cnn))
                {
                    command.Parameters.AddWithValue("@CodigoBarras", codigoBarras);

                    try
                    {
                        cnn.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                descripcion = reader["descripcionCorta"].ToString();
                                unidad = reader["unidad"].ToString();
                                codigointerno = reader["codigoproducto"].ToString();
                                renglon = reader["renglon"].ToString();
                                codRenglon2 = reader["codRenglon2"].ToString();
                                //modificacion por peticion de inventarios todo codigo de barras que escaneen su unidad es igual a 1
                                // Ajustar la unidad si no es 1-- 19 Agosto 2024
                                if (unidad != "1")
                                {
                                    unidad = "1";
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error al obtener la descripción del producto: " + ex.Message);
                    }
                }
            }

            return Tuple.Create(descripcion, unidad, codigointerno, renglon, codRenglon2);
        }



        private void btnAgregar_Click(object sender, EventArgs e)
        {
            // Intentar conectar a la base de datos
            SqlConnection cnn = new SqlConnection();
            cnn.ConnectionString = "Data Source=" + servidor + ";Initial Catalog=Inventarios;User Id="+userbd+";Password="+passbd;

            // Obtener los valores de los TextBox
            string codigo = txtCodigo.Text.Trim();
            string descripcion = txtDesc.Text.Trim();
            string unidadText = txtUnidad.Text.Trim();
            string cantidadText = txtCant.Text.Trim();
            string codinternotext = txtCodInterno.Text.Trim();
            string renglontext = txtRenglon.Text.Trim();
            string codRenglon2 = txtCodRenglon2.Text.Trim();
            // Verificar si alguna de las cajas de texto está vacía
            if (string.IsNullOrEmpty(codigo))
            {
                CustomMessageBox.Show("Falta CÓDIGO DE BARRAS por agregar. Complete todos los campos.", "Alto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtCodigo.Focus();
                return; // Salir del método si falta algún dato
            }
            // Verificar si alguna de las cajas de texto está vacía
            if (string.IsNullOrEmpty(descripcion))
            {

                CustomMessageBox.Show("Faltan DESCRIPCIÓN del producto por agregar. Complete todos los campos.", "Alto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtDesc.Focus();
                return; // Salir del método si falta algún dato
            }
            // Verificar si alguna de las cajas de texto está vacía
            if (string.IsNullOrEmpty(cantidadText))
            {
                CustomMessageBox.Show("Falta CANTIDAD de productos por agregar. Complete todos los campos.", "Alto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtCant.Focus();
                return; // Salir del método si falta algún dato
            }
            //valor asignado para la columna de sql server
            string ubicacion = "SIN UBICACION";
            // Obtener la dirección IP de la tablet
            string ipAddress = GetIPAddress();
            // Extraer el tercer objeto de la dirección IP
            string tercerObjeto = "";
            string[] ipParts = ipAddress.Split('.');
            tercerObjeto = ipParts.Length >= 3 ? ipParts[2] : "";

            // Convertir las cantidades de texto a números
            if (!int.TryParse(unidadText, out int unidad) || !int.TryParse(cantidadText, out int cantidad))
            {
                CustomMessageBox.Show("La cantidad y la unidad deben ser números enteros.", "Alto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return; // Salir del método si no se pueden convertir a números
            }
            //convertir el codigointerno y renglon a numeros enteros
            if (!int.TryParse(codinternotext, out int codigointerno) || !int.TryParse(renglontext, out int renglon))
            {
                CustomMessageBox.Show("El código interno y el renglón deben ser números enteros.", "Alto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return; // Salir del método si no se pueden convertir a números
            }

            // Calcular la cantidad total
            int cantidadTotal = unidad * cantidad;

            // Insertar los datos en la base de datos
            using (cnn)
            {
                string query = "INSERT INTO TempInventarios (codigobarras, cantidad, descripcion, ipSucursal, ubicacion, codigointerno, renglon, codBarRenglon2) VALUES (@Codigobarras, @Cantidad, @Descripcion, @IpSucursal, @ubicacion, @codinterno, @renglon, @codBarRenglon2)";
                
                SqlCommand command = new SqlCommand(query, cnn);
                command.Parameters.AddWithValue("@Codigobarras", codigo);
                command.Parameters.AddWithValue("@Cantidad", cantidadTotal);
                command.Parameters.AddWithValue("@Descripcion", descripcion);
                command.Parameters.AddWithValue("@IpSucursal", tercerObjeto);
                command.Parameters.AddWithValue("@ubicacion", ubicacion);
                command.Parameters.AddWithValue("@codinterno", codigointerno);
                command.Parameters.AddWithValue("@renglon", renglon);
                command.Parameters.AddWithValue("@codBarRenglon2", codRenglon2);

                try
                {
                    cnn.Open();
                    command.ExecuteNonQuery();
                    CustomMessageBox.Show("Datos agregados correctamente", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    txtCodAnterior.Text = txtCodigo.Text;
                    Limpiar();
                    cnn.Close();
                }
                catch (Exception ex)
                {
                    CustomMessageBox.Show("Error al insertar datos: " + ex, "Alto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                //contar las piezas que lleva el codigo escaneado SOLO EL CODIGO ESCANEADO
                using (cnn)
                {
                    string querySuma = "SELECT SUM(CAST(cantidad AS int)) FROM TempInventarios WHERE codigobarras = @PiezasContadas";

                    SqlCommand commandSuma = new SqlCommand(querySuma, cnn);
                    commandSuma.Parameters.AddWithValue("@PiezasContadas", txtCodAnterior.Text.Trim());

                    try
                    {
                        cnn.Open();
                        object result = commandSuma.ExecuteScalar();
                        if (result != null)
                        {
                            int sumaCantidad = Convert.ToInt32(result);
                            // Usa la variable sumaCantidad donde la necesites
                            txtPiezasContadas.Text = sumaCantidad.ToString();
                        }
                        else
                        {
                            txtPiezasContadas.Text = "0";
                        }
                        cnn.Close();
                    }
                    catch (Exception ex)
                    {
                        CustomMessageBox.Show("Error al obtener la suma de cantidad: " + ex.Message, "Alto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        Clipboard.SetText(ex.Message);
                    }
                }

                
            }
        }
        //metodo para limpiar las cajas de texto del form y puedan volver a escanear por cada insert
        private void Limpiar()
        {
            txtCodigo.Clear();
            txtDesc.Clear();
            txtUnidad.Clear();
            txtCant.Clear();
            txtCodInterno.Clear();
            txtRenglon.Clear();
            txtCodigo.Focus();
        }
        private void txtCodigo_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Verificar si la tecla presionada es una letra
            if (char.IsLetter(e.KeyChar))
            {
                // Cancelar la acción para evitar que la letra se escriba en la caja de texto
                e.Handled = true;
            }
        }
        //evento para suprimir digitos diferentes de letras en txtCantidad
        private void txtCant_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // Suprime la tecla Enter para evitar que agregue una nueva línea
                // poner el foco a cantidad
                txtCant.Focus();
            }
        }

        private void btnEnter_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtCodigo.Text))
            {
                CustomMessageBox.Show("Ingrese un código de barras por favor.", "Alto!", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtCodigo.Focus();
                return;
            }

            if (txtCodAnterior.Text == txtCodigo.Text)
            {
                CustomMessageBox.Show("ESTE PRODUCTO YA SE INSERTÓ", "Alto!", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            string codigoBarras = txtCodigo.Text.Trim();

            // Obtener la descripción corta y la unidad
            Tuple<string, string, string, string,string> datos = ObtenerDatosPorCodigoBarras(codigoBarras);

            // Mostrar la descripción en txtDesc y la unidad en txtUnidad
            txtDesc.Text = datos.Item1; //descripcion
            txtUnidad.Text = datos.Item2; //unidad
            txtCodInterno.Text = datos.Item3; //codigointerno
            txtRenglon.Text = datos.Item4; //renglon
            txtCodRenglon2.Text = datos.Item5; //codigorenglon2
            //--------------------------------------------------------------------------------------------------------------
            //CAMBIAR
            cambio = 0;
            flecha1.Visible = false;
            flecha2.Visible = true;
            // poner el foco a cantidad
            txtCant.Focus();
        }
        //esta clase contiene un metodo el cual es para hacer los messagebox con texto mas grande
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

        private string GetIPAddress()
        {
            string ipAddress = "";
            try
            {
                foreach (var intf in NetworkInterface.GetAllNetworkInterfaces())
                {
                    foreach (var addr in intf.GetIPProperties().UnicastAddresses)
                    {
                        if (!IPAddress.IsLoopback(addr.Address) && addr.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            ipAddress = addr.Address.ToString();

                            // Obtener el tercer objeto de la dirección IP
                            string[] ipParts = ipAddress.Split('.');
                            string tercerObjeto = ipParts.Length >= 3 ? ipParts[2] : "";

                            // Sustituir el tercer objeto por el numero de sucursal correcto
                            switch (tercerObjeto)
                            {
                                case "4":
                                    tercerObjeto = "27";
                                    break;
                                case "5":
                                    tercerObjeto = "6";
                                    break;
                                case "33":
                                    tercerObjeto = "34";
                                    break;
                                case "34":
                                    tercerObjeto = "33";
                                    break;
                                default:
                                    break;
                            }

                            // Reconstruir la dirección IP con el tercer objeto sustituido
                            ipAddress = $"{ipParts[0]}.{ipParts[1]}.{tercerObjeto}.{ipParts[3]}";

                            // Salir del bucle interno
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                MessageBox.Show("Error al obtener la dirección IP: " + e.Message);
            }
            return ipAddress;
        }
        //este evento verifica que los datos solo sean numericos
        private void txtCant_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Verificar si la tecla presionada es una letra
            if (char.IsLetter(e.KeyChar))
            {
                // Cancelar la acción para evitar que la letra se escriba en la caja de texto
                e.Handled = true;
            }
        }
        private void btnUno_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "1";
            }
            
            else
            {
                txtCant.Text += "1";
            }
        }

        private void btnDos_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "2";
            }
            else
            {
                txtCant.Text += "2";
            }
        }
        private void btnTres_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "3";
            }
            else
            {
                txtCant.Text += "3";
            }

        }

        private void btnCuatro_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "4";
            }
            else
            {
                txtCant.Text += "4";
            }
        }

        private void btnCinco_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "5";
            }
            else
            {
                txtCant.Text += "5";
            }
        }

        private void btnSeis_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "6";
            }
            else
            {
                txtCant.Text += "6";
            }
        }

        private void btnSiete_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "7";
            }
            else
            {
                txtCant.Text += "7";
            }
        }

        private void btnOcho_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "8";
            }
            else
            {
                txtCant.Text += "8";
            }
        }

        private void btnNueve_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "9";
            }
            else
            {
                txtCant.Text += "9";
            }
        }

        private void btnMenos_Click(object sender, EventArgs e)
        {
            string guion = "-";
            if (cambio == 1)
            {
                if (!txtCodigo.Text.Contains(guion))  // Verificar que el guion no esté presente
                {
                    txtCodigo.Text = guion + txtCodigo.Text;  // Agregar guion al principio
                }
            }
            else
            {
                if (!txtCant.Text.Contains(guion))  // Verificar que el guion no esté presente
                {
                    txtCant.Text = guion + txtCant.Text;  // Agregar guion al principio
                }
            }
        }

        private void btnCero_Click(object sender, EventArgs e)
        {
            if (cambio == 1)
            {
                txtCodigo.Text += "0";
            }
            else
            {
                txtCant.Text += "0";
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (cambio == 1 && txtCodigo.Text.Length > 0)
            {
                txtCodigo.Text = txtCodigo.Text.Remove(txtCodigo.Text.Length - 1);
            }
            else if (cambio == 0 && txtCant.Text.Length > 0)
            {
                txtCant.Text = txtCant.Text.Remove(txtCant.Text.Length - 1);
            }
        }
        private void btnCambiar_Click(object sender, EventArgs e)
        {
            //si el foco esta en txtCodigo...
            if (cambio == 1)
            {
                cambio = 0;
                flecha1.Visible = false;
                flecha2.Visible = true;
            }
            //el foco esta en txtCant...
            else
            {
                cambio = 1;
                flecha1.Visible = true;
                flecha2.Visible = false;
            }
        }
        private void Form2_FormClosed(object sender, FormClosedEventArgs e)
        {
            //Application.Exit();
        }
    }
    
}
