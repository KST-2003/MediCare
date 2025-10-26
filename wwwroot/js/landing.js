document.addEventListener("DOMContentLoaded", function () {

    // Select all elements that should be animated
    const animatedElements = document.querySelectorAll('.animate-in');

    if (animatedElements.length === 0) {
        return;
    }

    // The 'IntersectionObserver' watches elements
    // and runs a function when they enter the screen.
    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            // entry.isIntersecting is true if the element is in view
            if (entry.isIntersecting) {
                // Add the 'is-visible' class to trigger the CSS transition
                entry.target.classList.add('is-visible');

                // Stop observing this element once it's visible
                observer.unobserve(entry.target);
            }
        });
    }, {
        threshold: 0.1 // Trigger when 10% of the element is visible
    });

    // Tell the observer to watch each animated element
    animatedElements.forEach(element => {
        observer.observe(element);
    });

});