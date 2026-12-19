$(document).ready(function () {
    let selectedFields = [];
    let currentPage = 1;
    const pageSize = 20;
    let searchTimeout = null;

    // --- Initialization ---
    checkActiveDataset();
    setInterval(checkActiveDataset, 5000); // Check status every 5 seconds

    // --- Event Listenters ---

    $('#jsonFile').on('change', function () {
        const file = this.files[0];
        if (file) {
            $('#fileInfo').text(`نام فایل: ${file.name} (${(file.size / 1024 / 1024).toFixed(2)} MB)`);
            $('#uploadErrors').text('');
        }
    });

    $('#btnPreview').on('click', async function () {
        const file = $('#jsonFile')[0].files[0];
        if (!file) {
            $('#uploadErrors').text('لطفاً ابتدا یک فایل انتخاب کنید.');
            return;
        }

        try {
            $('#uploadErrors').text('');
            $('#btnPreview').prop('disabled', true).text('در حال بررسی...');

            const formData = new FormData();
            formData.append('file', file);

            const response = await $.ajax({
                url: '/api/import/preview',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false
            });

            if (response.success) {
                renderFields(response.fields);
                $('#sectionFields').removeClass('d-none');
            } else {
                $('#uploadErrors').text(response.message || 'خطا در پیش‌نمایش');
            }
        } catch (error) {
            $('#uploadErrors').text(error.responseJSON?.message || 'خطا در ارتباط با سرور');
        } finally {
            $('#btnPreview').prop('disabled', false).text('پیش‌نمایش ساختار');
        }
    });

    $('#btnSelectAll').on('click', function () {
        $('input[type="checkbox"]').prop('checked', true);
        updateSelectedCount();
    });

    $('#btnClearAll').on('click', function () {
        $('input[type="checkbox"]').prop('checked', false);
        updateSelectedCount();
    });

    $('#btnImport').on('click', async function () {
        const file = $('#jsonFile')[0].files[0];
        if (!file) return;

        if (selectedFields.length === 0) {
            alert('لطفاً حداقل یک فیلد را انتخاب کنید.');
            return;
        }

        try {
            $('#btnImport').prop('disabled', true);
            $('#importProgress').removeClass('d-none');
            $('#importResult').text('');

            const formData = new FormData();
            formData.append('file', file);
            selectedFields.forEach(field => formData.append('selectedFields', field));

            const response = await $.ajax({
                url: '/api/import',
                type: 'POST',
                data: formData,
                processData: false,
                contentType: false
            });

            if (response.success) {
                $('#importResult').html(`<div class="alert alert-success">${response.message}</div>`);
                $('#sectionSearch').removeClass('d-none');
                checkActiveDataset();
            } else {
                $('#importResult').html(`<div class="alert alert-danger">${response.message}</div>`);
            }
        } catch (error) {
            $('#importResult').html(`<div class="alert alert-danger">${error.responseJSON?.message || 'خطا در وارد کردن داده‌ها'}</div>`);
        } finally {
            $('#btnImport').prop('disabled', false);
            $('#importProgress').addClass('d-none');
        }
    });

    $('#searchInput').on('input', function () {
        const query = $(this).val().trim();
        clearTimeout(searchTimeout);

        if (!query) {
            $('#searchResults').empty();
            $('#searchResultCount').text('');
            $('#paginationNav').addClass('d-none');
            return;
        }

        searchTimeout = setTimeout(() => {
            performSearch(query, 1);
        }, 400); // Debounce 400ms
    });

    // --- Helper Functions ---

    async function checkActiveDataset() {
        try {
            const response = await $.ajax({ url: '/api/import/status', type: 'GET' });
            if (response.isActive) {
                $('#sectionSearch').removeClass('d-none');
                $('#activeDatasetInfo').text(`داده‌های فعال: ${response.indexName} (${response.documentCount} سند)`);
            } else {
                // Don't hide if user is already searching, but maybe show a message
                if ($('#sectionSearch').is(':visible') && $('#searchResults').is(':empty')) {
                     // Keep it visible if they were searching
                } else {
                     $('#sectionSearch').addClass('d-none');
                }
            }
        } catch (e) {
            console.error("Failed to check status", e);
        }
    }

    function renderFields(fields) {
        const $list = $('#fieldsList');
        $list.empty();
        selectedFields = [];

        fields.forEach(field => {
            const $item = $(`
                <div class="form-check">
                    <input class="form-check-input field-checkbox" type="checkbox" value="${field}" id="chk_${field.replace(/\./g, '_')}">
                    <label class="form-check-label" for="chk_${field.replace(/\./g, '_')}">
                        ${field}
                    </label>
                </div>
            `);
            $list.append($item);
        });

        $('.field-checkbox').on('change', updateSelectedCount);
    }

    function updateSelectedCount() {
        selectedFields = [];
        $('.field-checkbox:checked').each(function () {
            selectedFields.push($(this).val());
        });
        $('#selectedCount').text(`تعداد فیلدهای انتخاب شده: ${selectedFields.length}`);
    }

    async function performSearch(query, page) {
        currentPage = page;
        try {
            const response = await $.ajax({
                url: `/api/search?q=${encodeURIComponent(query)}&page=${page}&pageSize=${pageSize}`,
                type: 'GET'
            });

            if (response.success) {
                renderResults(response);
            } else {
                $('#searchResults').empty();
                $('#searchResultCount').text('نتیجه‌ای یافت نشد.');
            }
        } catch (error) {
            console.error(error);
            $('#searchResults').empty();
            $('#searchResultCount').text('خطا در جستجو.');
        }
    }

    function renderResults(response) {
        const $container = $('#searchResults');
        $container.empty();
        $('#searchResultCount').text(`یافت شد: ${response.total} نتیجه`);

        if (response.items.length === 0) {
            $container.append('<div class="text-center text-muted my-3">هیچ موردی یافت نشد.</div>');
            $('#paginationNav').addClass('d-none');
            return;
        }

        response.items.forEach(item => {
            const $itemDiv = $('<div class="list-group-item mb-2"></div>');
            
            // Render dynamic fields
            if (item.displayData && Object.keys(item.displayData).length > 0) {
                Object.entries(item.displayData).forEach(([key, value]) => {
                    const $row = $(`
                        <div class="mb-1">
                            <span class="search-item-field">${key}:</span>
                            <span class="search-item-value">${value}</span>
                        </div>
                    `);
                    $itemDiv.append($row);
                });
            } else {
                $itemDiv.text('داده‌ای برای نمایش وجود ندارد.');
            }

            $container.append($itemDiv);
        });

        renderPagination(response.total);
    }

    function renderPagination(total) {
        const $nav = $('#paginationNav');
        const $ul = $('#paginationUl');
        $ul.empty();

        const totalPages = Math.ceil(total / pageSize);
        if (totalPages <= 1) {
            $nav.addClass('d-none');
            return;
        }

        $nav.removeClass('d-none');

        // Previous Button
        const $prev = $(`<li class="page-item ${currentPage === 1 ? 'disabled' : ''}"><a class="page-link" href="#">قبلی</a></li>`);
        $prev.on('click', function(e) {
            e.preventDefault();
            if (currentPage > 1) performSearch($('#searchInput').val(), currentPage - 1);
        });
        $ul.append($prev);

        // Page Numbers (simplified: showing current, prev, and next)
        for (let i = Math.max(1, currentPage - 2); i <= Math.min(totalPages, currentPage + 2); i++) {
            const $li = $(`<li class="page-item ${i === currentPage ? 'active' : ''}"><a class="page-link" href="#">${i}</a></li>`);
            $li.on('click', function(e) {
                e.preventDefault();
                performSearch($('#searchInput').val(), i);
            });
            $ul.append($li);
        }

        // Next Button
        const $next = $(`<li class="page-item ${currentPage === totalPages ? 'disabled' : ''}"><a class="page-link" href="#">بعدی</a></li>`);
        $next.on('click', function(e) {
            e.preventDefault();
            if (currentPage < totalPages) performSearch($('#searchInput').val(), currentPage + 1);
        });
        $ul.append($next);
    }
});
