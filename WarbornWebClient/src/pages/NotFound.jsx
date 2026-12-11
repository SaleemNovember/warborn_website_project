import { Link } from "react-router-dom"
import { usePageTitle } from "../hooks/usePageTitle"
import "../global.css"

const NotFound = () => {
    usePageTitle("Page not found")

    return (
        <div>
            <header className="welcome-text">
                <h1>404</h1>
            </header>
            <p style={{ textAlign: "center" }}>The page you are looking for does not exist.</p>
            <p style={{ textAlign: "center" }}>
                <Link to="/">Back to home</Link>
            </p>
        </div>
    )
}

export default NotFound
