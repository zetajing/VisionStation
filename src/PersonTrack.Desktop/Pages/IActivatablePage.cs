namespace PersonTrack.Desktop.Pages;

/// <summary>页面被切换到前台时刷新数据的可选接口。</summary>
public interface IActivatablePage
{
    void OnActivated();
}

