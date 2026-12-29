using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.Storage
{
    public interface IImageService
    {
        Task<string> SaveTruckImageAsync(Stream content, string fileName, long length);
        void DeleteTruckImage(string imageUrl);
        Task<string> SavePodImageAsync(Stream content, string fileName, long length,CancellationToken cancellationToken = default);
        void DeletePodImage(string imageUrl);
    }
}
