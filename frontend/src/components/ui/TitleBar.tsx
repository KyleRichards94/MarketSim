
// title bar component
import './TitleBar.css'
import {Button} from "react-bootstrap";

export function TitleBar(){
    return (
        <>
            <div className="title-bar bg-dark text-light">
                <span className="title-bar-left">
                    <Hamburger />
                </span>
                <span className="title-bar-center">
                    Market Sim
                </span>
                <span className="title-bar-right">
                     <a href={"/login"}>
                    <Button className="border-light" variant="dark"> Login </Button>
                    </a>
                </span>
            </div>
        </>
    )
}

export function Hamburger(){
    return (
        <>
            <div className="hamburger-container">
                <span className="hamburger-handle hamburger-top"/>
                <span className="hamburger-handle hamburger-middle"/>
                <span className="hamburger-handle hamburger-bottom"/>
            </div>
        </>
    )
}