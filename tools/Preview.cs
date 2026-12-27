// Render the real form with sample names, without starting an audio session.
using System;
using System.Drawing;
using System.Windows.Forms;

class Preview {
    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var ui=new Duo(true)) {
            ui.FormBorderStyle=FormBorderStyle.None;
            ui.ClientSize=new Size(604,478);
            ui.Show();
            ui.Update();
            foreach(Control c in ui.Controls) {
                if(c is ComboBox) {
                    var box=(ComboBox)c;
                    box.Items.Add(new Output("Bluetooth headphones B","B"));
                    box.SelectedIndex=0;
                }
                if(c is Label && c.Top==104) c.Text="Bluetooth headphones A";
                if(c is NumericUpDown && (((NumericUpDown)c).Maximum!=400 || ((NumericUpDown)c).Value!=0))
                    throw new Exception("Unexpected delay range or initial value.");
            }
            ui.Refresh();
            using(var bitmap=new Bitmap(ui.ClientSize.Width,ui.ClientSize.Height)) {
                ui.DrawToBitmap(bitmap,ui.ClientRectangle);
                if(bitmap.GetPixel(40,400).ToArgb()==ui.BackColor.ToArgb()) throw new Exception("Missing controls");
                bitmap.Save("preview.png",System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
