using System.Threading.Tasks;

namespace CMS
{
    public interface IContent
    {
        /// <summary>Loads and indexes the content on Unity's main thread before returning.</summary>
        void Index();

        ValueTask IndexAsync();
        T Get<T>(ContentId contentId); 
    }
}
