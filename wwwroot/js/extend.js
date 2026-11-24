function ShowNotify(message, tipe) {
    DevExpress.ui.notify({
        message: message,
        type: tipe,
        displayTime: 3000,
        position: {
            my: "bottom center",
            at: "bottom center",
            offset: "0 -30"
        },
        width: 300,              // Lebar maksimum
        minWidth: 200,           // Lebar minimum
        animation: {
            show: {
                type: "fade",
                duration: 400,
                from: 0,
                to: 1
            },
            hide: {
                type: "fade",
                duration: 400,
                to: 0
            }
        },
        wrapperAttr: {
            style: "text-align: center;"  
        }
    });
}



function ConfirmDelete() {
    var result = DevExpress.ui.dialog.custom({
        title: "Confirmation",
        messageHtml: "<div class=row><div class='col-12 text-center' style='font-size:50px;color:#ed4040;'><i class='fas fa-question-circle'></i></div><div class='col-12 text-center' style='font-size:14px;'>Are you sure you want to delete this data? Please confirm your action</div></div>",
        buttons: [
            { text: "Yes", type: "danger", onClick: function () { return true } },
            { text: "No", type: "default", onClick: function () { return false } }
        ]
    });
    $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("background-color", "#3c8dbc");
    $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("color", "white");
    
    return result;
}
function Confirm(message) {
    var result = DevExpress.ui.dialog.custom({
        title: "Confirmation",
        messageHtml: "<div class=row><div class='col-12 text-center' style='font-size:50px;color:#ed4040;'><i class='fas fa-question-circle'></i></div><div class='col-12 text-center' style='font-size:14px;'>" + message +" Please confirm your action</div></div>",
        buttons: [
            { text: "Yes", type: "danger", onClick: function () { return true } },
            { text: "No", type: "default", onClick: function () { return false } }
        ]
    });
    $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("background-color", "#3c8dbc");
    $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("color", "white");

    return result;
}

function Message(message, tipe) {
    if (tipe == 'e') {
        var result = DevExpress.ui.dialog.custom({

            title: "Error",
            messageHtml: "<div class=row><div class='col-12 text-center' style='font-size:50px;color:#ed4040;'><i class='fas fa-times-circle'></i></div><div class='col-12 text-center' style='font-size:14px;'>" + message + "</div></div>",
            buttons: [
                { text: "OK", type: "default", onClick: function () { return } }
            ]
        });
        $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("background-color", "#3c8dbc");
        $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("color", "white");

        return result;
    }
    else if (tipe == 'i') {
        var result = DevExpress.ui.dialog.custom({

            title: "Information",
            messageHtml: "<div class=row><div class='col-12 text-center' style='font-size:50px;color:#5475ed;'><i class='fas fa-info-circle'></i></div><div class='col-12 text-center' style='font-size:14px;'>" + message + "</div></div>",
            buttons: [
                { text: "OK", type: "default", onClick: function () { return } }
            ]
        });
        $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("background-color", "#3c8dbc");
        $(".dx-dialog .dx-popup-title").find("div:contains('Confirmation')").parent().css("color", "white");

        return result;
    }


}

//function setCookie(name, value, days) {
//    var expires = "";
//    if (days) {
//        var date = new Date();
//        date.setTime(date.getTime() + (days * 24 * 60 * 60 * 1000));
//        expires = "; expires=" + date.toUTCString();
//    }
//    document.cookie = name + "=" + (value || "") + expires + "; path=/";
//}
//function getCookie(name) {
//    var nameEQ = name + "=";
//    var ca = document.cookie.split(';');
//    for (var i = 0; i < ca.length; i++) {
//        var c = ca[i];
//        while (c.charAt(0) == ' ') c = c.substring(1, c.length);
//        if (c.indexOf(nameEQ) == 0) return c.substring(nameEQ.length, c.length);
//    }
//    return null;
//}
//function eraseCookie(name) {
//    document.cookie = name + '=; Path=/; Expires=Thu, 01 Jan 1970 00:00:01 GMT;';
//}

