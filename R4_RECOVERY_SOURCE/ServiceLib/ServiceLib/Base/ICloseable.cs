using System;

namespace ServiceLib.Base;

public interface ICloseable
{
	event EventHandler? RequestClose;
}
