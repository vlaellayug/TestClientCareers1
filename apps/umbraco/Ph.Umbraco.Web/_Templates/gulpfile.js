const { parallel } = require("gulp");
const gulp = require("gulp");
const sass = require("gulp-sass")(require('sass'));
const sourcemaps = require('gulp-sourcemaps');
//const browserSync = require("browser-sync").create();
const svgSprite = require('gulp-svg-sprite');
const plumber = require("gulp-plumber");
const notify = require("gulp-notify");
const eslint = require('gulp-eslint');
const spriteConfig = {
    shape: {
        dimension: { // Set maximum dimensions
            maxWidth: 32,
            maxHeight: 32
        }
    },
    mode: {
        symbol: {
            dest: "./",
            sprite: './Images/sprite.svg', //generated sprite name
            example: {
                dest: "./Images/sprite.html"
            }
        }
    }
};
// Compile SVG icons into one sprite.svg
function generateSvgIcons() {
    return gulp
        //.src('Images/svgs/*.svg')
        .src('../wwwroot/Images/svgs/*.svg')
        .pipe(svgSprite(spriteConfig))
        .pipe(gulp.dest('../wwwroot/'));
}
// Compile .scss to .css file
function compileCSS() {
    return gulp
        .src("Css/style.scss")
        .pipe(plumber({
            errorHandler: notify.onError("Error: <%= error.message %>")
        }))
        .pipe(sourcemaps.init())
        .pipe(sass({ outputStyle: "compressed" }))
        .pipe(sourcemaps.write('./'))
        .pipe(gulp.dest("../wwwroot/Css"))
        //.pipe(browserSync.stream());
}
function app_offline() {
    return gulp
        .src(['app_offline.htm'])
        .pipe(gulp.dest('../../'))
}
function validateJS() {
    return gulp
        .src(['../wwwroot/Scripts/*.js'])
        .pipe(eslint({}))
        .pipe(eslint.format())
}
// Watch for changes
function watch() {
    gulp.watch("Css/**/*.scss", compileCSS);
    gulp.watch("../wwwroot/Scripts/**/*.js", validateJS);
    gulp.watch('app_offline.htm', app_offline);
    gulp.watch('../wwwroot/Images/svgs/*.svg', generateSvgIcons);
}
// exports.default = watch;
exports.default = parallel(watch, generateSvgIcons, compileCSS, validateJS);