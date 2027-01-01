const trailer = document.querySelector('dialog');
const video = trailer.querySelector('video');
document.querySelector('#watch').addEventListener('click', () => {
    trailer.showModal();
    video.play().catch(() => video.controls = true);
});
document.querySelector('#close').addEventListener('click', () => trailer.close());
trailer.addEventListener('click', event => {
    if (event.target === trailer) trailer.close();
});
trailer.addEventListener('close', () => video.pause());
