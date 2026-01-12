// GALTA Agenda - JavaScript Principal

// Cerrar alertas automáticamente
document.addEventListener('DOMContentLoaded', function () {
    // Auto-cerrar alertas después de 5 segundos
    const alerts = document.querySelectorAll('.alert');
    alerts.forEach(function (alert) {
        setTimeout(function () {
            alert.style.opacity = '0';
            setTimeout(function () {
                alert.remove();
            }, 300);
        }, 5000);
    });

    // Menú hamburguesa para móvil
    const hamburger = document.getElementById('hamburger');
    const nav = document.querySelector('.main-nav');

    if (hamburger) {
        hamburger.addEventListener('click', function () {
            nav.classList.toggle('active');
        });
    }
});