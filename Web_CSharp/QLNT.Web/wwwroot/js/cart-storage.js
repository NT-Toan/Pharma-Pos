(() => {
    // Dùng chung một khóa localStorage để giữ giỏ khi chuyển trang hoặc tải lại.
    const key = 'qlnt-cart-v1';
    let cart = {};
    try {
        const saved = JSON.parse(localStorage.getItem(key) || '{}');
        // Chỉ nhận mục có tên trường số lượng hợp lệ và giá trị từ 1 đến 999.
        const savedCart = saved || {};
        for (const name of Object.keys(savedCart)) {
            const quantity = savedCart[name];
            if (name.startsWith('soluong-') && Number.isInteger(quantity) && quantity > 0 && quantity <= 999) {
                cart[name] = quantity;
            }
        }
    } catch {
        cart = {};
    }

    const badge = document.getElementById('nav-cart-count');
    // Số cạnh liên kết Giỏ hàng là số loại thuốc đang chọn.
    function updateBadge() {
        const count = Object.keys(cart).length;
        badge.textContent = count;
        badge.hidden = count === 0;
    }

    window.qlntCart = {
        // Trả bản sao để trang gọi cập nhật số lượng rồi ghi lại toàn bộ giỏ.
        read: function () {
            return { ...cart };
        },
        write: function (quantities) {
            cart = { ...quantities };
            try {
                localStorage.setItem(key, JSON.stringify(cart));
            } catch {
            }
            updateBadge();
        }
    };
    updateBadge();
})();
