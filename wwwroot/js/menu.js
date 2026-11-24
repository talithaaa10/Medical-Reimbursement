document.addEventListener('DOMContentLoaded', function () {
    function removeActiveClassFromAll() {
        document.querySelectorAll('.s-sidebar-item, .s-sidebar-section').forEach(el => {
            el.classList.remove('active');
        });
    }

    function setActiveLink() {
        var currentPath = window.location.pathname.toLowerCase();
        if (currentPath.endsWith('/')) currentPath = currentPath.slice(0, -1);
        if (currentPath === "") currentPath = "/";

        //console.log("🔍Aktifkan menu untuk: " + currentPath);

        var links = document.querySelectorAll('.s-sidebar-link[href]:not([data-bs-toggle])');
        let foundActive = false;

        links.forEach(function (link) {
            var hrefFull = link.getAttribute('href');
            if (!hrefFull) return;

            var href = hrefFull.split('?')[0].split('#')[0].toLowerCase();
            if (href.endsWith('/')) href = href.slice(0, -1);
            if (href === "") href = "/";

            if (currentPath === href || (href !== "/" && currentPath.startsWith(href + '/'))) {
                if (!foundActive) {
                    foundActive = true;

                    //console.log("✅ Menu cocok ditemukan:");
                    //console.log("   → Href asli:     ", hrefFull);
                    //console.log("   → Href normal:   ", href);
                    //console.log("   → Current path:  ", currentPath);

                    var parentItem = link.closest('.s-sidebar-item');
                    if (parentItem) {
                        parentItem.classList.add('active');
                        //console.log("   → ✅ Tambahkan 'active' ke: ", parentItem);

                        let parent = parentItem.parentElement;
                        while (parent) {
                            if (parent.classList.contains('s-sidebar-section') ||
                                parent.classList.contains('s-sidebar-item')) {
                                parent.classList.add('active');

                                if (parent.classList.contains('has-children')) {
                                    var submenu = parent.querySelector('.collapse');
                                    var toggleLink = parent.querySelector('a[data-bs-toggle="collapse"]');

                                    if (submenu) submenu.classList.add('show');
                                    parent.classList.add('open');

                                    if (toggleLink) {
                                        var menuId = toggleLink.getAttribute('href').substring(1);
                                        localStorage.setItem(menuId, 'open');
                                    }
                                }
                            }
                            parent = parent.parentElement;
                        }
                    }
                    //else {
                    //    console.warn("   → ❌ .s-sidebar-item tidak ditemukan!");
                    //}
                }
            }
        });

        //if (!foundActive) {
        //    console.warn("❌ Tidak ada menu yang cocok untuk:", window.location.pathname);
        //}
    }

    function restoreMenuState() {
        document.querySelectorAll('.s-sidebar-section.has-children > a[data-bs-toggle="collapse"]').forEach(function (item) {
            var menuId = item.getAttribute('href').substring(1);
            var state = localStorage.getItem(menuId);
            var parent = item.closest('.s-sidebar-section');
            if (state === 'open' && parent) {
                parent.classList.add('open');
                var submenu = parent.querySelector('.collapse');
                if (submenu) submenu.classList.add('show');
            }
        });
    }

    function toggleAndSaveMenuState(link, parentSection) {
        var menuId = link.getAttribute('href').substring(1);
        var isOpen = parentSection.classList.toggle('open');
        var submenu = parentSection.querySelector('.collapse');
        if (submenu) submenu.classList.toggle('show');
        localStorage.setItem(menuId, isOpen ? 'open' : 'closed');
    }

    // Jalankan
    restoreMenuState();
    setActiveLink();

    // Event listener
    document.querySelectorAll('.s-sidebar-link').forEach(function (link) {
        var parentItem = link.closest('.s-sidebar-item');

        if (parentItem && parentItem.classList.contains('has-children')) {
            link.addEventListener('click', function (e) {
                e.preventDefault();
                var parentSection = link.closest('.s-sidebar-section');
                toggleAndSaveMenuState(link, parentSection);
            });
        } else {
            link.addEventListener('click', function (e) {
                e.preventDefault();
                removeActiveClassFromAll();

                if (parentItem) {
                    parentItem.classList.add('active');
                    let parent = parentItem.parentElement;
                    while (parent) {
                        if (parent.classList.contains('s-sidebar-section') ||
                            parent.classList.contains('s-sidebar-item')) {
                            parent.classList.add('active');
                        }
                        parent = parent.parentElement;
                    }
                }

                const group = this.dataset.group;
                if (group) localStorage.setItem('group_menu', group);

                const href = link.getAttribute('href');
                if (href) window.location.href = href;
            });
        }
    });
});
//document.addEventListener('DOMContentLoaded', function () {
//    // Function to remove 'active' class from all items
//    function removeActiveClassFromAll() {
//        document.querySelectorAll('.s-sidebar-item, .s-sidebar-section').forEach(function (item) {
//            item.classList.remove('active');
//        });
//    }

//    // Function to set active class based on current URL
//    function setActiveLink() {
//        var currentUrl = window.location.pathname; // Dapatkan path tanpa query string
//        var links = document.querySelectorAll('.s-sidebar-link');

//        links.forEach(function (link) {
//            var href = link.getAttribute('href').split('?')[0]; // Ambil href tanpa query string

//            // Normalisasi URL
//            var normalizedCurrentUrl = currentUrl.replace(/\/$/, ""); // Hapus garis miring di akhir
//            var normalizedHref = href.replace(/\/$/, ""); // Hapus garis miring di akhir

//            // Periksa kesamaan
//            if (normalizedCurrentUrl === normalizedHref || normalizedCurrentUrl.startsWith(normalizedHref + '/')) {
//                var parentItem = link.closest('.s-sidebar-item');
//                if (parentItem) {
//                    parentItem.classList.add('active');

//                    // Tambahkan kelas 'active' ke semua section parent
//                    let parent = parentItem.parentElement;
//                    while (parent) {
//                        if (parent.classList.contains('s-sidebar-section') || parent.classList.contains('s-sidebar-item')) {
//                            parent.classList.add('active');
//                        }
//                        parent = parent.parentElement;
//                    }
//                }
//            }
//        });
//    }

//    // Function to toggle and save menu state
//    function toggleAndSaveMenuState(link, parentItem) {
//        var menuId = link.getAttribute('href').substring(1);
//        var isOpen = parentItem.classList.toggle('open');
//        localStorage.setItem(menuId, isOpen ? 'open' : 'closed');
//    }

//    // Function to close all menus on initial load
//    function closeAllMenus() {
//        var menuItems = document.querySelectorAll('.s-sidebar-section.has-children');
//        menuItems.forEach(function (parent) {
//            parent.classList.remove('open'); // Pastikan parent section tidak terbuka
//            var submenu = parent.querySelector('.collapse');
//            if (submenu) {
//                submenu.classList.remove('show'); // Pastikan submenu tertutup
//            }
//        });
//    }

//    // Function to restore menu state (if previously opened)
//    function restoreMenuState() {
//        var menuItems = document.querySelectorAll('.s-sidebar-section.has-children > a');

//        menuItems.forEach(function (item) {
//            var menuId = item.getAttribute('href').substring(1);
//            var state = localStorage.getItem(menuId);

//            var parent = item.parentElement;
//            var submenu = parent.querySelector('.collapse');

//            if (state === 'open') {
//                parent.classList.add('open');
//                if (submenu) {
//                    submenu.classList.add('show');
//                }
//            }
//        });


//        const active_group = localStorage.getItem('group_menu');        

//        var grup_as = "";
//        var grup_sp = "";
//        var grup_mt = "";
//        var grup_ad = "";
//        if (active_group) {
//            if (active_group == 'AS') {
//                grup_as = document.getElementById('link_as');
//                grup_as.click();
//            }
//            if (active_group == 'SP') {
//                grup_sp = document.getElementById('link_sp');
//                grup_sp.click();                
//            }
//            else if (active_group == 'MT') {                
//                grup_mt = document.getElementById('link_mt');
//                grup_mt.click();                
//            }
//            else if (active_group == 'AD') {               

//                grup_ad = document.getElementById('link_ad');
//                grup_ad.click();                
//            }
            
//        }
//    }

//    // Close all menus on initial load
//    closeAllMenus();

//    // Set active link when the DOM is fully loaded
//    setActiveLink();

//    // Restore menu state when the DOM is fully loaded (if saved in localStorage)
//    restoreMenuState();

//    // Add event listeners to all sidebar links
//    var links = document.querySelectorAll('.s-sidebar-link');

//    links.forEach(function (link) {
//        var parentItem = link.closest('.s-sidebar-item');

//        if (parentItem && parentItem.classList.contains('has-children')) {
//            link.addEventListener('click', function (event) {
//                event.preventDefault(); // Mencegah perilaku default link
//                var parent = link.closest('.s-sidebar-section');
//                toggleAndSaveMenuState(link, parent);
                
//            });
//        } else {
//            link.addEventListener('click', function (event) {
//                // Mencegah perilaku default link
//                event.preventDefault();

//                // Hapus kelas 'active' dari semua item
//                removeActiveClassFromAll();

//                // Tambahkan kelas 'active' ke parent li item yang diklik
//                if (parentItem) {
//                    parentItem.classList.add('active');

//                    // Tambahkan kelas 'active' ke semua section parent
//                    let parent = parentItem.parentElement;
//                    while (parent) {
//                        if (parent.classList.contains('s-sidebar-section') || parent.classList.contains('s-sidebar-item')) {
//                            parent.classList.add('active');
//                        }
//                        parent = parent.parentElement;
//                    }
//                }

//                const group = this.dataset.group;
//                localStorage.setItem('group_menu', group);
//                //console.log(group);

//                // Navigasi ke href link setelah set active
//                window.location.href = link.getAttribute('href');
//            });
//        }
//    });
//});