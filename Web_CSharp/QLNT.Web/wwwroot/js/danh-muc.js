(() => {
    const search = document.getElementById('search');
    const category = document.getElementById('category');
    const products = [...document.querySelectorAll('#product-list .product')];
    const count = document.getElementById('catalog-count');
    const empty = document.getElementById('search-empty');
    const pagination = document.getElementById('catalog-pagination');
    const previous = document.getElementById('previous-page');
    const next = document.getElementById('next-page');
    const current = document.getElementById('current-page');
    // Mỗi trang hiển thị tối đa tám thẻ trong danh sách đang khớp.
    const pageSize = 8;
    let page = 1;
    let matching = products;

    // Lấy đúng đoạn kết quả của trang hiện tại và khóa nút khi đã tới đầu hoặc cuối.
    function renderPage() {
        const pageCount = Math.ceil(matching.length / pageSize);
        const start = (page - 1) * pageSize;
        const visible = new Set(matching.slice(start, start + pageSize));
        for (const product of products) {
            product.hidden = !visible.has(product);
        }
        count.textContent = matching.length + ' thuốc';
        empty.hidden = matching.length > 0;
        pagination.hidden = pageCount < 2;
        previous.disabled = page === 1;
        next.disabled = page >= pageCount;
        current.textContent = page;
    }

    // Lọc theo mã, tên và loại thuốc. Mỗi lần thay tiêu chí sẽ quay về trang đầu.
    function filter() {
        const keyword = search.value.trim().toLocaleLowerCase('vi-VN');
        matching = [];
        for (const product of products) {
            const text = (product.dataset.code + ' ' + product.dataset.name).toLocaleLowerCase('vi-VN');
            const matchesCategory = category.value === '' || category.value === product.dataset.category;
            if (text.includes(keyword) && matchesCategory) {
                matching.push(product);
            }
        }

        page = 1;
        renderPage();
    }
    search.addEventListener('input', filter);
    category.addEventListener('change', filter);
    previous.addEventListener('click', () => {
        page--;
        renderPage();
    });
    next.addEventListener('click', () => {
        page++;
        renderPage();
    });

    for (const product of products) {
        const input = product.querySelector('.quantity');
        const feedback = product.querySelector('.product-feedback');
        const key = 'soluong-' + product.dataset.code;
        function showQuantity() {
            const quantity = window.qlntCart.read()[key];
            if (quantity) {
                feedback.textContent = quantity + ' trong giỏ';
            } else {
                feedback.textContent = '';
            }
        }
        showQuantity();
        // Cộng số lượng mới với số lượng đã chọn rồi kiểm tra giới hạn tồn và số loại thuốc.
        product.querySelector('.add-to-cart').addEventListener('click', () => {
            if (!input.reportValidity()) {
                return;
            }

            const cart = window.qlntCart.read();
            const quantity = (cart[key] || 0) + Number(input.value);
            if (quantity > Number(input.max)) {
                feedback.textContent = 'Chỉ có thể đặt tối đa ' + input.max + ' cho thuốc n?y.';
                return;
            }
            if (!cart[key] && Object.keys(cart).length >= 30) {
                feedback.textContent = 'Giỏ hàng chỉ chứa tối đa 30 loại thuốc.';
                return;
            }
            cart[key] = quantity;
            window.qlntCart.write(cart);
            showQuantity();
        });
    }
    filter();
})();
