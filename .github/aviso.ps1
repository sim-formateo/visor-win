# Ventana de aviso para la prueba de "cierra el aviso que estorba".
# Se fuerza al frente: un MessageBox normal puede quedarse detras.
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$sig = @"
using System; using System.Runtime.InteropServices; using System.Windows.Forms;
public class Aviso {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  public static void Mostrar() {
    Form f = new Form();
    f.Text = "Aviso de prueba";
    f.Width = 420; f.Height = 220;
    f.StartPosition = FormStartPosition.CenterScreen;
    Button b = new Button();
    b.Text = "Aceptar"; b.Left = 150; b.Top = 110; b.Width = 100;
    b.DialogResult = DialogResult.OK;
    f.Controls.Add(b);
    f.Shown += delegate(object s, EventArgs e) { SetForegroundWindow(f.Handle); };
    f.ShowDialog();
  }
}
"@
Add-Type -TypeDefinition $sig -ReferencedAssemblies System.Windows.Forms, System.Drawing
[Aviso]::Mostrar()
