$(document).on("click", ".btnExportar", function () {
    const id = $(this).data("id");
    const baseUrl = $(this).data("url");

    const fullUrl = `${baseUrl}&IdSolicitud=${id}`;

    window.open(fullUrl, "_blank");
});
