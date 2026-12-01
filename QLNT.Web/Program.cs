using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
// Đăng ký Razor Pages và lưu lịch sử đơn theo phiên trong bộ nhớ máy chủ.
builder.Services.AddRazorPages();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1);
    options.Cookie.Name = ".QLNT.Session";
    options.Cookie.IsEssential = true;
});
// Giữ khóa Data Protection trên đĩa để cookie do web phát hành vẫn có thể được giải mã sau khi khởi động lại.
var thuMucKhoa = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
Directory.CreateDirectory(thuMucKhoa);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(thuMucKhoa));

var app = builder.Build();
// Khi chạy ngoài môi trường phát triển, dùng trang lỗi chung cho lỗi chưa được xử lý.
if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");
// Phục vụ CSS, JavaScript và hình ảnh trong wwwroot.
app.UseStaticFiles();
app.UseRouting();
// Mở phiên trước khi handler Razor Pages đọc hoặc ghi lịch sử đơn.
app.UseSession();
app.UseAuthorization();
app.MapRazorPages();
app.Run();
