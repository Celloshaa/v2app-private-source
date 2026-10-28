using System.Threading.Tasks;

namespace ServiceLib.Base;

public interface IWindowDialog
{
	Task<bool> ShowDialogAsync<TViewModel>(TViewModel vm) where TViewModel : class;
}
