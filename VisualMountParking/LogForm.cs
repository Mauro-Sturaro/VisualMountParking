using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VisualMountParking
{
	public partial class LogForm : Form
	{
		public LogForm()
		{
			InitializeComponent();
		}
		public void WriteLine(string message)
		{
			Write(message + "\r\n");
		}
		public void Write(string message)
		{
			if (IsDisposed)
				return;
			if (InvokeRequired)
			{
				BeginInvoke(new Action<string>(Write), message);
				return;
			}
			txt.AppendText(message);
		}
	}


}
