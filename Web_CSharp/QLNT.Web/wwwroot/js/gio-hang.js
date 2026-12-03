(() => {
    const count = document.getElementById('selected-count');
    const total = document.getElementById('estimated-total');
    const subtotal = document.getElementById('cart-subtotal');
    const productDiscount = document.getElementById('cart-product-discount');
    const discount = document.getElementById('cart-discount');
    const promotionName = document.getElementById('promotion-name');
    const cart = document.getElementById('cart-items');
    const reviewButton = document.getElementById('review-order');
    const dialog = document.getElementById('review-dialog');
    const confirmButton = document.getElementById('confirm-order');
    const empty = document.getElementById('cart-empty');
    const checkout = document.querySelector('.checkout');
    const form = document.getElementById('order-form');
    const voucher = document.getElementById('MaVoucher');
    const voucherMessage = document.getElementById('voucher-message');
    const province = document.getElementById('province');
    const ward = document.getElementById('ward');
    const addressDetail = document.getElementById('address-detail');
    const fullAddress = document.getElementById('DiaChi');
    const addressHelp = document.getElementById('address-help');
    const addressPicker = document.getElementById('address-picker');
    const money = new Intl.NumberFormat('vi-VN');
    const percent = new Intl.NumberFormat('vi-VN', {maximumFractionDigits: 2});
    // Ghép danh mục mới nạp từ máy chủ với số lượng trong giỏ lưu tại trình duyệt.
    const catalog = document.getElementById('catalog-data').content;
    const saved = window.qlntCart.read();
    const catalogInputs = catalog.querySelectorAll('.quantity');
    const isPostback = form.dataset.postback === 'true';
    const inputs = [];
    const available = new Set();
    for (const input of catalogInputs) {
        available.add(input.name);
        let quantity = Number(saved[input.name]);
        if (isPostback) {
            quantity = Number(input.value);
        }

        if (quantity > 0) {
            inputs.push(input);
        }
    }

    for (const input of inputs) {
        if (!isPostback) {
            input.value = saved[input.name];
        }
    }
    // Phát hiện mã trong giỏ đã biến mất khỏi danh mục đang bán.
    const missing = Object.keys(saved).filter(key => !available.has(key));
    let quote = null;
    // Đánh số yêu cầu để bỏ phản hồi báo giá đã cũ khi người dùng sửa giỏ liên tục.
    let quoteVersion = 0;
    let appliedVoucher = '';
    let confirmed = false;
    let submitting = false;
    function setOptions(select, placeholder, items) {
        select.replaceChildren(new Option(placeholder, ''));
        for (const item of items) select.add(new Option(item.name, String(item.code)));
    }
    // Ghép số nhà hoặc thôn ấp, xã và tỉnh thành địa chỉ gửi lên máy chủ.
    function updateAddress() {
        const selectedProvince = province.selectedOptions[0]?.textContent || '';
        const selectedWard = ward.selectedOptions[0]?.textContent || '';
        const detail = addressDetail.value.trim();
        fullAddress.value = province.value && ward.value && detail
            ? [detail, selectedWard, selectedProvince].join(', ') : '';
        fullAddress.setCustomValidity(fullAddress.value.length > 200
            ? 'Địa chỉ đầy đủ không được quá 200 ký tự.' : '');
    }
    // Cho phép nhập trực tiếp địa chỉ khi dịch vụ địa giới không phản hồi.
    function manualAddress() {
        addressPicker.hidden = true;
        province.required = false;
        ward.required = false;
        addressDetail.required = false;
        province.disabled = true;
        ward.disabled = true;
        fullAddress.readOnly = false;
        fullAddress.placeholder = 'Nhập số nhà, đường/thôn ấp, xã/phường, tỉnh/thành phố';
        addressHelp.textContent = 'Chưa tải được danh sách địa giới. Bạn có thể nhập địa chỉ đầy đủ bằng tay.';
    }
    async function loadProvinces() {
        try {
            const response = await fetch('https://provinces.open-api.vn/api/v2/');
            if (!response.ok) throw new Error('API không phản hồi');
            const data = await response.json();
            if (!Array.isArray(data) || !data.length) throw new Error('Danh sách tỉnh trống');
            setOptions(province, 'Chọn tỉnh/thành phố', data);
            province.disabled = false;
            province.required = true;
            ward.required = true;
            addressDetail.required = true;
            fullAddress.readOnly = true;
            addressHelp.textContent = 'Chọn tỉnh, xã và nhập số nhà; địa chỉ đầy đủ sẽ tự điền.';
        } catch { manualAddress(); }
    }
    // Nạp xã theo tỉnh vừa chọn và bỏ phản hồi nếu tỉnh đã đổi trong lúc chờ.
    province.addEventListener('change', async () => {
        setOptions(ward, province.value ? 'Đang tải xã/phường...' : 'Chọn tỉnh/thành phố trước', []);
        ward.disabled = true;
        updateAddress();
        if (!province.value) return;
        const selectedCode = province.value;
        try {
            const response = await fetch('https://provinces.open-api.vn/api/v2/w/?province=' + encodeURIComponent(selectedCode));
            if (!response.ok) throw new Error('API không phản hồi');
            const data = await response.json();
            if (!Array.isArray(data) || !data.length) throw new Error('Danh sách xã trống');
            if (province.value !== selectedCode) return;
            setOptions(ward, 'Chọn xã/phường/đặc khu', data);
            ward.disabled = false;
            addressHelp.textContent = 'Chọn xã/phường và nhập số nhà để hoàn tất địa chỉ.';
        } catch {
            if (province.value === selectedCode) manualAddress();
        }
    });
    ward.addEventListener('change', updateAddress);
    addressDetail.addEventListener('input', updateAddress);
    if (fullAddress.value) {
        manualAddress();
        addressHelp.textContent = 'Bạn có thể chỉnh sửa địa chỉ nhận hàng.';
    }
    else if (inputs.length) loadProvinces();
    for (const input of inputs) {
        // Mỗi phần tử danh sách mang dữ liệu cần cho phần giỏ hoặc bước xem lại.
        const item = document.createElement('li');
        item.dataset.ma = input.name.slice('soluong-'.length);
        const details = document.createElement('div');
        const name = document.createElement('strong');
        name.textContent = input.dataset.name;
        const lineTotal = document.createElement('small');
        details.append(name, lineTotal);
        const label = document.createElement('label');
        label.append('Số lượng ', input);
        const remove = document.createElement('button');
        remove.type = 'button';
        remove.textContent = 'Bỏ';
        remove.setAttribute('aria-label', 'Bỏ ' + input.dataset.name + ' khỏi giỏ');
        remove.addEventListener('click', () => {
            inputs.splice(inputs.indexOf(input), 1);
            item.remove();
            update();
        });
        input.required = true;
        input.addEventListener('input', update);
        item.append(details, label, remove);
        cart.append(item);
    }
    if (missing.length && form.dataset.catalogLoaded === 'true') {
        const notice = document.createElement('p');
        notice.className = 'notice notice-error';
        notice.textContent = 'Thuốc không còn đặt được: ' + missing.map(key => key.slice('soluong-'.length)).join(', ');
        cart.before(notice);
    }
    // Đồng bộ số lượng với giỏ lưu cục bộ rồi yêu cầu máy chủ báo giá mới.
    async function update() {
        let selected = 0;
        let sum = 0;
        const quantities = {};
        for (const input of inputs) {
            const quantity = Number(input.value);
            input.closest('li').querySelector('small').textContent = '';
            if (Number.isInteger(quantity) && quantity > 0) {
                selected++;
                quantities[input.name] = quantity;
                sum += quantity * Number(input.dataset.price);
            }
        }
        empty.hidden = inputs.length > 0;
        checkout.hidden = inputs.length === 0;
        if (form.dataset.catalogLoaded === 'true') window.qlntCart.write(quantities);
        count.textContent = selected + ' thuốc';
        subtotal.textContent = money.format(sum) + ' đ';
        productDiscount.textContent = '0 đ';
        discount.textContent = '0 đ';
        total.textContent = selected ? 'Đang tính…' : '0 đ';
        promotionName.textContent = '';
        reviewButton.disabled = true;
        quote = null;
        const version = ++quoteVersion;
        if (!selected || inputs.some(input => !input.checkValidity())) return;
        const gio = inputs.filter(i => Number(i.value) > 0).map(i =>
            i.name.slice('soluong-'.length) + ':' + Number.parseInt(i.value, 10)).join(',');
        try {
            const response = await fetch(form.dataset.quoteUrl + '&gio=' + encodeURIComponent(gio) +
                '&maVoucher=' + encodeURIComponent(appliedVoucher));
            const result = await response.json();
            // Chỉ dùng kết quả báo giá của lần cập nhật gần nhất.
            if (version !== quoteVersion) return;
            if (!result.hopLe) {
                total.textContent = 'Chưa tính được';
                promotionName.textContent = result.thongBao;
                return;
            }
            quote = result;
            for (const dong of result.cacDong) {
                const item = [...cart.children].find(li => li.dataset.ma === dong.ma);
                const input = inputs.find(i => i.name === 'soluong-' + dong.ma);
                if (item && input) {
                    const rate = Number(dong.phanTramGiam);
                    item.firstElementChild.textContent = input.dataset.name + ' × ' + input.value +
                        (rate > 0 ? ' · giảm ' + percent.format(rate) + '%' : '') +
                        ' · ' + money.format(dong.thanhTien) + ' đ';
                }
            }
            subtotal.textContent = money.format(result.tongGoc) + ' đ';
            productDiscount.textContent = money.format(result.giamSanPham) + ' đ';
            discount.textContent = money.format(result.giamHoaDon) + ' đ';
            total.textContent = money.format(result.tongThanhToan) + ' đ';
            const mucGiam = 'giảm ' + percent.format(result.phanTramGiamHoaDon) + '%';
            promotionName.textContent = result.maVoucher ? 'Voucher ' + result.maVoucher + ' · ' + mucGiam :
                result.maCTKMHD ? 'Khuyến mãi hóa đơn ' + result.maCTKMHD + ' · ' + mucGiam +
                ' (mốc ' + money.format(result.mucTienHD) + ' đ)' : 'Không có khuyến mãi hóa đơn';
            if (appliedVoucher && !result.maVoucher)
                voucherMessage.textContent = 'Mã hợp lệ; mốc giảm hóa đơn có lợi hơn nên được áp dụng.';
            reviewButton.disabled = false;
        } catch {
            if (version === quoteVersion) total.textContent = 'Chưa tính được';
        }
    }
    // Xóa trạng thái voucher đã áp dụng khi khách sửa mã.
    voucher?.addEventListener('input', () => {
        appliedVoucher = ''; voucherMessage.textContent = ''; update();
    });
    document.getElementById('apply-voucher')?.addEventListener('click', async () => {
        const code = voucher.value.trim();
        if (!code) { voucherMessage.textContent = 'Nhập mã voucher để kiểm tra.'; update(); return; }
        try {
            const response = await fetch(form.dataset.voucherUrl + '&ma=' + encodeURIComponent(code));
            const result = await response.json();
            if (voucher.value.trim() !== code) return;
            appliedVoucher = result.hopLe ? code : '';
            voucherMessage.textContent = result.thongBao;
        } catch { voucherMessage.textContent = 'Chưa kiểm tra được voucher lúc này.'; }
        update();
    });
    // Kiểm tra thông tin nhận hàng và trình bày lại báo giá trước khi gửi.
    function showReview() {
        if (!addressPicker.hidden && (!province.value || !ward.value || !addressDetail.value.trim())) {
            addressHelp.textContent = 'Hãy chọn tỉnh, xã/phường và nhập số nhà hoặc thôn/ấp.';
            (!province.value ? province : !ward.value ? ward : addressDetail).focus();
            return;
        }
        if (!fullAddress.value.trim() || fullAddress.value.length > 200) {
            addressHelp.textContent = 'Hãy nhập địa chỉ đầy đủ, tối đa 200 ký tự.';
            fullAddress.focus();
            return;
        }
        if (!form.reportValidity()) return;
        if (!quote) return;
        if (voucher.value.trim() && appliedVoucher !== voucher.value.trim()) {
            voucherMessage.textContent = 'Bấm Áp dụng để kiểm tra voucher hoặc xóa mã này.';
            voucher.focus(); return;
        }
        const list = document.getElementById('review-items');
        list.replaceChildren();
        for (const input of inputs) {
            const quantity = Number.parseInt(input.value, 10) || 0;
            if (quantity <= 0) continue;
            const item = document.createElement('li');
            const thanhTien = quote.cacDong.find(d => d.ma === input.name.slice('soluong-'.length))?.thanhTien;
            const giam = quote.cacDong.find(d => d.ma === input.name.slice('soluong-'.length))?.phanTramGiam || 0;
            item.textContent = input.dataset.name + ' × ' + quantity +
                (giam > 0 ? ' · giảm ' + percent.format(giam) + '%' : '') +
                ' — ' + money.format(thanhTien ?? quantity * Number(input.dataset.price)) + ' đ';
            list.append(item);
        }
        if (!list.children.length) return;
        document.getElementById('review-customer').textContent = document.getElementById('HoTen').value.trim();
        document.getElementById('review-phone').textContent = document.getElementById('SDT').value.trim();
        document.getElementById('review-address').textContent = document.getElementById('DiaChi').value.trim();
        document.getElementById('review-voucher').textContent = quote.maVoucher || 'Không áp dụng';
        document.getElementById('review-product-discount').textContent = productDiscount.textContent;
        document.getElementById('review-promotion').textContent = promotionName.textContent + ' · giảm ' + discount.textContent;
        const payment = document.querySelector('input[name="PhuongThucThanhToan"]:checked');
        document.getElementById('review-payment').textContent = ({
            Online: 'Chuyển khoản online (chờ đối chiếu)',
            TaiCuaHang: 'Thanh toán tại cửa hàng',
            COD: 'COD – Thanh toán khi giao hàng'
        })[payment?.value] || '';
        document.getElementById('review-total').textContent = total.textContent;
        dialog.showModal();
    }
    reviewButton.addEventListener('click', showReview);
    document.getElementById('back-to-order').addEventListener('click', () => dialog.close());
    confirmButton.addEventListener('click', () => { confirmed = true; });
    // Chỉ gửi sau bước xác nhận và chặn gửi lặp khi đang chờ phản hồi.
    form.addEventListener('submit', event => {
        if (submitting) {
            event.preventDefault();
        } else if (!confirmed) {
            event.preventDefault();
            showReview();
        } else {
            submitting = true;
            confirmButton.disabled = true;
        }
    });
    update();
})();
