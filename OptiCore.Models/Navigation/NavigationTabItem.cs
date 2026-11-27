using System.ComponentModel;

namespace OptiCore.Models.Navigation;

/// <summary>
/// [v3.2.0] 사이드바/헤더 탭 네비게이션 한 항목.
/// </summary>
/// <remarks>
/// <para>
/// Phase 2A에서는 모델만 정의. 실제 UI 바인딩은 Phase 3에서.
/// </para>
/// <para>
/// [불변] <see cref="Id"/>, <see cref="Title"/>, <see cref="IconKey"/>는 생성 후 변경 금지.
/// [가변] <see cref="IsSelected"/>만 변경 가능하며 PropertyChanged 발화.
/// </para>
/// </remarks>
public sealed class NavigationTabItem : INotifyPropertyChanged
{
    private bool _isSelected;

    /// <summary>고유 식별자 (예: "dashboard", "game_engine"). 변경 금지.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>표시 이름 (예: "대시보드", "게임 부스트"). 변경 금지.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>VectorIcons.xaml의 PathGeometry 키 (예: "IconDashboard"). 변경 금지.</summary>
    public string IconKey { get; init; } = string.Empty;

    /// <summary>현재 선택된 탭인지 여부.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}