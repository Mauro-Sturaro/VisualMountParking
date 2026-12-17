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
	public partial class EditCommand : Form
	{
		public EditCommand()
		{
			InitializeComponent();
		}

		public CommandUri Command { get; set; }
		 

		private void EditCommand_Load(object sender, EventArgs e)
		{
			if(Command == null)
				Command = new CommandUri();

			foreach (var verb in Enum.GetNames(typeof(CommandVerb))){
				cmbVerb.Items.Add(verb);
			}
			cmbVerb.SelectedIndex= (int)Command.CommandVerb;
			txtURI.Text = Command.Uri;
			txtBody.Text = Command.Body;
		}

		private void cmbVerb_SelectedIndexChanged(object sender, EventArgs e)
		{

		}

		private void btOK_Click(object sender, EventArgs e)
		{
			FillCommand(Command);

			DialogResult= DialogResult.OK;
			Close();
		}

		private async void btTest_Click(object sender, EventArgs e)
		{
			var cmd = new CommandUri();
			FillCommand(cmd);

			// Il dispositivo può essere lento o non rispondere: la finestra deve restare
			// reattiva, quindi niente attesa sincrona sul thread dell'interfaccia.
			btTest.Enabled = false;
			UseWaitCursor = true;
			try
			{
				var ut = new WebUtils();
				using (var result = await ut.RunCommandURIAsync(cmd))
				{
					if (result.IsSuccessStatusCode)
					{
						var resp = await result.Content.ReadAsStringAsync();
						if (resp.Length > 1000)
							resp = resp.Substring(0, 1000);
						ShowResult(resp, "Command Result", MessageBoxIcon.Information);
					}
					else
					{
						ShowResult($"Return code={result.StatusCode}", "Command Result", MessageBoxIcon.Exclamation);
					}
				}
			}
			catch (Exception ex)
			{
				ShowResult(ex.Message, ex.GetType().Name, MessageBoxIcon.Error);
			}
			finally
			{
				if (!IsDisposed)
				{
					UseWaitCursor = false;
					btTest.Enabled = true;
				}
			}
		}

		private void ShowResult(string text, string caption, MessageBoxIcon icon)
		{
			// la finestra può essere stata chiusa durante l'attesa
			if (!IsDisposed)
				MessageBox.Show(this, text, caption, MessageBoxButtons.OK, icon);
		}

		private void FillCommand(CommandUri cmd)
		{
			Enum.TryParse(cmbVerb.Text, out CommandVerb verb);
			cmd.CommandVerb = verb;

			cmd.Uri = txtURI.Text;
			cmd.Body = txtBody.Text;
		}
	}
}
