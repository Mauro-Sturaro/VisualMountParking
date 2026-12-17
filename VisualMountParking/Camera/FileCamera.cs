using System;
using System.Drawing;
using System.Threading.Tasks;
using VisualMountParking.Properties;

namespace VisualMountParking.Camera
{
    internal class FileCamera : ICamera
    {
        string _FilePath;
        private readonly LogOnChange _log = new LogOnChange("Camera file");

        public void Initialize(string settings)
        {
            _FilePath = settings;  
        }

        public Task<Bitmap> LoadImageAsync()
        {
            try
            {
                var image = Image.FromFile(_FilePath);
                if (! (image is  Bitmap))
                    image = new Bitmap(image);
                _log.Success();
                return Task.FromResult((Bitmap)image);

            }
            catch (Exception ex)
            {
                _log.Failure($"immagine non caricata da '{_FilePath}': {ex.GetType().Name}: {ex.Message}");
                return Task.FromResult(Resources.error);
            }

        }
        public void Dispose()
        {
            System.GC.SuppressFinalize(this);
        }
    }

}
