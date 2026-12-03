using UnityEngine;

/// <summary>
/// Nội dung cốt truyện theo từng vùng đất: thẻ tiêu đề khi bước vào và những "lời thì thầm"
/// xuất hiện khi người chơi đi tới các điểm trên đường (toạ độ theo bố cục tilemap thực tế).
/// </summary>
public static class LandLore
{
    public struct TitleCard
    {
        public string chapter;
        public string title;
        public string subtitle;
        public Color accent;
    }

    public struct WhisperPoint
    {
        public Vector2 position;
        public float radius;
        public string text;
        public bool ominous;

        public WhisperPoint(float x, float y, float r, string line, bool isOminous = false)
        {
            this.position = new Vector2(x, y);
            this.radius = r;
            this.text = line;
            this.ominous = isOminous;
        }
    }

    public static bool TryGetTitle(LandTheme theme, out TitleCard card)
    {
        card = new TitleCard { accent = new Color(1f, 0.82f, 0.4f) };
        switch (theme)
        {
            case LandTheme.ForestStart:
                card.chapter = "KHỞI HÀNH";
                card.title = "RỪNG SAO KHỞI ĐẦU";
                card.subtitle = "Nơi tấm bản đồ cổ bắt đầu dẫn lối...";
                return true;
            case LandTheme.DarkForest:
                card.chapter = "VÙNG ĐẤT I  ·  MẢNH CHÌA KHÓA 1/4";
                card.title = "RỪNG HẮC ÁM";
                card.subtitle = "Sương mù dày đặc che giấu mảnh chìa khóa đầu tiên";
                card.accent = new Color(0.65f, 1f, 0.55f);
                return true;
            case LandTheme.AncientCave:
                card.chapter = "VÙNG ĐẤT II  ·  MẢNH CHÌA KHÓA 2/4";
                card.title = "HANG ĐỘNG CỔ XƯA";
                card.subtitle = "Đội quân xương khô vẫn canh giữ lòng đất suốt ngàn năm";
                card.accent = new Color(0.6f, 0.8f, 1f);
                return true;
            case LandTheme.GuardianBattlefield:
                card.chapter = "VÙNG ĐẤT III  ·  MẢNH CHÌA KHÓA 3/4";
                card.title = "CHIẾN TRƯỜNG CỔ ĐẠI";
                card.subtitle = "Nơi những hộ vệ cổ xưa đã ngã xuống... và thức dậy";
                card.accent = new Color(1f, 0.55f, 0.3f);
                return true;
            case LandTheme.CursedTemple:
                card.chapter = "VÙNG ĐẤT IV  ·  MẢNH CHÌA KHÓA 4/4";
                card.title = "NGÔI ĐỀN BỊ NGUYỀN RỦA";
                card.subtitle = "Lời nguyền ngàn năm phong ấn mảnh chìa khóa cuối cùng";
                card.accent = new Color(0.78f, 0.55f, 1f);
                return true;
            case LandTheme.TreasureSanctum:
                card.chapter = "HỒI KẾT";
                card.title = "THÁP KHO BÁU TỐI THƯỢNG";
                card.subtitle = "Bốn mảnh hợp nhất — chiếc rương đang chờ chủ nhân xứng đáng";
                card.accent = new Color(1f, 0.86f, 0.35f);
                return true;
        }
        return false;
    }

    public static WhisperPoint[] GetWhispers(LandTheme theme)
    {
        switch (theme)
        {
            case LandTheme.ForestStart:
                return new[]
                {
                    new WhisperPoint(-16f, 3f, 4f, "Tấm bản đồ cũ kỹ trong tay bạn bỗng ấm lên... những nét mực cổ đang phát sáng."),
                    new WhisperPoint(2f, 0f, 3.5f, "Bản đồ vẽ bốn vùng đất bí ẩn — mỗi nơi cất giấu một mảnh của chiếc chìa khóa cổ."),
                    new WhisperPoint(15f, 0f, 3.5f, "Cánh cổng cổ phía trước rung lên khe khẽ. Hành trình thật sự bắt đầu từ đây.")
                };
            case LandTheme.DarkForest:
                return new[]
                {
                    new WhisperPoint(-26f, -1.5f, 4f, "Những tán cây cổ thụ như đang dõi theo từng bước chân của bạn..."),
                    new WhisperPoint(4f, -3f, 6f, "Tiếng tù và của tộc Orc vang lên đâu đó trong sương mù!", true),
                    new WhisperPoint(14.5f, 11f, 3.5f, "Lối mòn dẫn lên ngọn đồi phía Bắc... có ánh vàng le lói trên đỉnh đồi."),
                    new WhisperPoint(36f, 23f, 4f, "Tấm bản đồ rung lên dữ dội — mảnh chìa khóa ở rất gần!")
                };
            case LandTheme.AncientCave:
                return new[]
                {
                    new WhisperPoint(-4f, -4f, 4f, "Không khí lạnh buốt... tiếng xương khô lạo xạo vọng lại từ sâu trong hang.", true),
                    new WhisperPoint(26.5f, 13f, 3f, "Những dấu chân cổ dẫn lên tầng trên. Đừng để ngọn đuốc nào tắt..."),
                    new WhisperPoint(-6.5f, 24f, 3f, "Tầng cuối cùng. Ánh sáng từ căn phòng phía Đông đang gọi bạn."),
                    new WhisperPoint(33.5f, 28f, 3f, "Căn phòng phong ấn! Mảnh chìa khóa thứ hai đang ngân lên trong bóng tối.")
                };
            case LandTheme.GuardianBattlefield:
                return new[]
                {
                    new WhisperPoint(-44f, -4f, 4f, "Gió lạnh rít qua chiến trường cổ... linh hồn các chiến binh vẫn chưa yên nghỉ."),
                    new WhisperPoint(-12f, -3.5f, 4f, "Mặt đất rung chuyển — các Hộ Vệ đã cảm nhận được những mảnh chìa khóa trên người bạn!", true)
                };
            case LandTheme.CursedTemple:
                return new[]
                {
                    new WhisperPoint(0f, -2f, 3f, "Những ngọn lửa tím bùng lên khi bạn bước vào... Ngôi đền đã thức giấc.", true),
                    new WhisperPoint(0f, 1.6f, 2.2f, "Bia đá cổ thì thầm những câu đố của người xưa. Chỉ kẻ thông tuệ mới phá được phong ấn.")
                };
            case LandTheme.TreasureSanctum:
                return new[]
                {
                    new WhisperPoint(0.4f, 12.5f, 3.5f, "Trên đỉnh tháp, chiếc rương cổ tỏa hào quang rực rỡ... bốn mảnh chìa khóa đang rung lên đồng thanh.")
                };
        }
        return new WhisperPoint[0];
    }

    public static string GetBossName(Component boss, out string epithet)
    {
        if (boss is CursedTempleGuardian)
        {
            epithet = "Linh hồn canh giữ mảnh chìa khóa cuối cùng";
            return "HỘ VỆ ĐỀN CỔ";
        }
        if (boss is BossBringer)
        {
            epithet = "Kẻ mang lời nguyền từ bóng tối";
            return "SỨ GIẢ HẮC ÁM";
        }
        if (boss is BossLevel1)
        {
            epithet = "Kẻ gác cổng của phong ấn cổ";
            return "THỦ LĨNH HỘ VỆ";
        }
        epithet = "Kẻ thống trị ngàn năm của Tháp Kho Báu";
        return "CHÚA TỂ KHO BÁU";
    }
}
